// Copyright (c) ppy Pty Ltd <contact@ppy.sh> & GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE & LICENCE-OSU file in the repository root for full licence text.

using System;
using System.Buffers;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using osu.Framework;
using osu.Framework.Bindables;
using osu.Framework.Extensions;
using osu.Framework.Logging;
using osu.Framework.Platform;
using osu.Game.Rulesets.Configuration;

namespace osu.Game.Rulesets
{
    public abstract class RulesetStore : IDisposable, IRulesetStore
    {
        private const string ruleset_library_prefix = @"osu.Game.Rulesets";
        private const string config_filename = @"rulesets.json";
        private const string pending_updates_filename = @".pending.json";
        private const string staging_directory_name = @".staging";
        private const string manifest_filename = @"manifest.json";
        private const int pending_updates_schema_version = 1;
        private const long maximum_package_file_size = 64 * 1024 * 1024;
        private const long maximum_package_manifest_size = 1024 * 1024;
        private const int maximum_package_entries = 256;

        private static readonly Regex culture_pattern = new Regex(@"^[A-Za-z0-9]+(?:[-_][A-Za-z0-9]+)*$", RegexOptions.Compiled);
        private static readonly Regex sha256_pattern = new Regex(@"^[0-9a-fA-F]{64}$", RegexOptions.Compiled);
        private static readonly SearchValues<char> path_separators = SearchValues.Create(@"/\");

        private readonly object installLock = new object();

        protected readonly Dictionary<Assembly, Type> LoadedAssemblies = new Dictionary<Assembly, Type>();
        protected readonly HashSet<Assembly> UserRulesetAssemblies = new HashSet<Assembly>();
        protected readonly Storage? RulesetStorage;
        protected readonly RulesetManagementConfig Config = new RulesetManagementConfig();

        private readonly List<RulesetEvent> events = new List<RulesetEvent>();

        private readonly HashSet<string> presentRulesetNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public BindableBool BlockUnseenRulesets => Config.BlockUnseenRulesets;

        /// <summary>
        /// Loaded rulesets of all states.
        /// </summary>
        /// <remarks>Note: This doesn't include broken rulesets.</remarks>
        public IEnumerable<RulesetInfo> AllRulesets => AvailableRulesets.Concat(DisabledRulesets);

        /// <summary>
        /// All available rulesets.
        /// </summary>
        public abstract IEnumerable<RulesetInfo> AvailableRulesets { get; }

        /// <summary>
        /// Rulesets that are disabled.
        /// </summary>
        public virtual List<RulesetInfo> DisabledRulesets => Config.DisabledRulesets;

        /// <summary>
        /// (Filenames of) rulesets that threw exceptions on load or caused the game to crash.
        /// </summary>
        public virtual List<string> BrokenRulesetFilenames => Config.BrokenRulesetFilenames;

        /// <inheritdoc />
        /// <summary>
        /// A chronological list of ruleset loading events.
        /// </summary>
        public virtual IEnumerable<RulesetEvent> Events => events;

        public event Action<RulesetLoadEvent>? OnLoaded;

        public event Action<RulesetErrorEvent>? OnError;

        protected RulesetStore(Storage? storage = null)
        {
            // On android in release configuration assemblies are loaded from the apk directly into memory.
            // We cannot read assemblies from cwd, so should check loaded assemblies instead.
            loadFromAppDomain();

            // This check prevents Android from attempting to load the rulesets from disk,
            // as the underlying path "AppContext.BaseDirectory" returns an empty string on Android.
            // See https://github.com/xamarin/xamarin-android/issues/3489.
            if (!string.IsNullOrEmpty(RuntimeInfo.StartupDirectory))
                loadFromDisk();

            // the event handler contains code for resolving dependency on the game assembly for rulesets located outside the base game directory.
            // It needs to be attached to the assembly lookup event before the actual call to loadUserRulesets() else rulesets located out of the base game directory will fail
            // to load as unable to locate the game core assembly.
            AppDomain.CurrentDomain.AssemblyResolve += resolveRulesetDependencyAssembly;

            RulesetStorage = storage?.GetStorageForDirectory(@"rulesets");

            if (RulesetStorage == null)
                return;

            if (RulesetStorage.Exists(config_filename))
            {
                using var configStream = RulesetStorage.GetStream(config_filename);
                using var sr = new StreamReader(configStream);

                try
                {
                    Config = JsonConvert.DeserializeObject<RulesetManagementConfig>(sr.ReadToEnd()) ?? new RulesetManagementConfig();
                }
                catch (Exception e)
                {
                    Logger.Error(e, @"An error occurred while deserializing the ruleset config.");
                }
            }
            else
            {
                Logger.Log(@"The ruleset configuration file doesn't exist, creating.");
            }

            applyPendingRulesetUpdates(RulesetStorage);
            deleteReplacedRulesets(RulesetStorage);
            deleteUnreferencedStagingDirectories(RulesetStorage);
            loadUserRulesets(RulesetStorage);
        }

        /// <summary>
        /// Write the ruleset configuration into the external storage.
        /// </summary>
        public void SaveConfiguration()
        {
            if (RulesetStorage == null)
                return;

            try
            {
                using var configStream = RulesetStorage.GetStream(config_filename, FileAccess.Write, FileMode.Create);
                using var sw = new StreamWriter(configStream);
                sw.Write(JsonConvert.SerializeObject(Config, Formatting.Indented));
            }
            catch (Exception e)
            {
                Logger.Error(e, @"Failed to save ruleset configuration.");
            }
        }

        /// <summary>
        /// Tells if custom rulesets make the game crash and which one (namely <see cref="RulesetManagementConfig.RulesetCausedCrashLastTime"/>),
        /// then reset it.
        /// </summary>
        /// <returns>The name of the disabled ruleset file.</returns>
        public string? FireAndForgetLastCrash()
        {
            string? lastName = Config.RulesetCausedCrashLastTime;

            Config.RulesetCausedCrashLastTime = null;
            SaveConfiguration();
            return lastName;
        }

        /// <summary>
        /// Stages a downloaded ruleset package for installation on the next launch, replacing any installed copy of the same
        /// assembly. The package may either be a single ruleset dll or a resource package zip (main assembly, localized
        /// satellite assemblies and manifest) as published by the custom ruleset release pipeline.
        /// </summary>
        /// <param name="downloadedPath">The local path of the downloaded file.</param>
        /// <param name="expectedHash">The MD5 hash the main ruleset assembly must have, if known.</param>
        /// <param name="packageSha256">The SHA-256 hash the downloaded resource package archive must have, if known.</param>
        /// <returns>Whether the package was staged for installation on next launch.</returns>
        public bool TryInstallRulesetPackage(string downloadedPath, string? expectedHash = null, string? packageSha256 = null)
        {
            if (RulesetStorage == null)
                return false;

            lock (installLock)
            {
                try
                {
                    if (packageSha256 != null || isZipArchive(downloadedPath))
                        return stageResourcePackage(downloadedPath, expectedHash, packageSha256);

                    return stageSingleAssembly(downloadedPath, expectedHash);
                }
                catch (Exception e)
                {
                    Logger.Error(e, @"Failed to stage the ruleset package for installation.");
                    return false;
                }
            }
        }

        private bool stageSingleAssembly(string downloadedPath, string? expectedHash)
        {
            if (!isRulesetAssembly(downloadedPath))
            {
                Logger.Log(@"[Ruleset] The downloaded file is not a ruleset assembly (dll), discarding.");
                return false;
            }

            string actualHash;
            using (var hashStream = File.OpenRead(downloadedPath))
                actualHash = hashStream.ComputeMD5Hash();

            if (!string.IsNullOrEmpty(expectedHash) && !string.Equals(actualHash, expectedHash, StringComparison.OrdinalIgnoreCase))
            {
                Logger.Log($@"[Ruleset] The downloaded ruleset assembly does not match the expected hash ({actualHash} != {expectedHash}), discarding.");
                return false;
            }

            string? assemblyName = getRulesetAssemblyName(downloadedPath);

            if (assemblyName == null)
                return false;

            string stagingDirectory = createStagingDirectory();

            try
            {
                string targetPath = $@"{assemblyName}.dll";
                string stagedPath = $@"{stagingDirectory}/{targetPath}";
                long size;
                string sha256;

                using (var sourceStream = File.OpenRead(downloadedPath))
                    (size, sha256) = writeStagedFile(sourceStream, stagedPath);

                var update = new PendingRulesetUpdate
                {
                    AssemblyName = assemblyName,
                    StagingDirectory = stagingDirectory,
                    ExpectedHash = actualHash,
                    Files = new List<PendingRulesetFile>
                    {
                        new PendingRulesetFile
                        {
                            TargetPath = targetPath,
                            StagedPath = stagedPath,
                            Size = size,
                            Sha256 = sha256,
                        },
                    },
                    RemovedFiles = collectStaleResourceFiles(assemblyName, new HashSet<string>(StringComparer.OrdinalIgnoreCase)),
                };

                if (!addPendingUpdate(update))
                {
                    deleteStagingDirectory(stagingDirectory);
                    return false;
                }

                Logger.Log($@"[Ruleset] Staged ruleset assembly {targetPath} for installation on next launch.");
                return true;
            }
            catch
            {
                deleteStagingDirectory(stagingDirectory);
                throw;
            }
        }

        private bool stageResourcePackage(string downloadedPath, string? expectedHash, string? packageSha256)
        {
            if (!string.IsNullOrEmpty(packageSha256))
            {
                string actualPackageSha256;
                using (var stream = File.OpenRead(downloadedPath))
                    actualPackageSha256 = stream.ComputeSHA2Hash();

                if (!string.Equals(actualPackageSha256, packageSha256, StringComparison.OrdinalIgnoreCase))
                {
                    Logger.Log($@"[Ruleset] The downloaded resource package does not match the expected SHA-256 ({actualPackageSha256} != {packageSha256}), discarding.");
                    return false;
                }
            }

            string stagingDirectory = createStagingDirectory();

            try
            {
                using (var fileStream = File.OpenRead(downloadedPath))
                using (var archive = new ZipArchive(fileStream, ZipArchiveMode.Read))
                {
                    var entries = archive.Entries;

                    if (entries.Count == 0 || entries.Count > maximum_package_entries)
                        throw new InvalidDataException($@"Resource package has an invalid number of entries ({entries.Count}).");

                    var entriesByName = new Dictionary<string, ZipArchiveEntry>(StringComparer.Ordinal);

                    foreach (var entry in entries)
                    {
                        string name = entry.FullName;

                        if (!isSafeArchivePath(name))
                            throw new InvalidDataException($@"Resource package contains an unsafe entry path '{name}'.");
                        if (!entriesByName.TryAdd(name, entry))
                            throw new InvalidDataException($@"Resource package contains a duplicate entry '{name}'.");
                    }

                    if (!entriesByName.TryGetValue(manifest_filename, out var manifestEntry))
                        throw new InvalidDataException(@"Resource package has no manifest.json.");
                    if (manifestEntry.Length > maximum_package_manifest_size)
                        throw new InvalidDataException(@"Resource package manifest.json is too large.");

                    string manifestText;

                    using (var reader = new StreamReader(manifestEntry.Open(), Encoding.UTF8))
                        manifestText = reader.ReadToEnd();

                    JObject manifest;

                    try
                    {
                        manifest = JObject.Parse(manifestText);
                    }
                    catch (JsonReaderException e)
                    {
                        throw new InvalidDataException(@"Resource package manifest.json is not valid JSON.", e);
                    }

                    if (getManifestInt64(manifest, "schemaVersion") != 1)
                        throw new InvalidDataException(@"Resource package has an unsupported schemaVersion.");
                    if (getManifestString(manifest, "version") is not { Length: > 0 })
                        throw new InvalidDataException(@"Resource package manifest has no version.");
                    if (getManifestString(manifest, "rulesetId") is { Length: 0 })
                        throw new InvalidDataException(@"Resource package manifest has an empty rulesetId.");

                    string assemblyName = getManifestString(manifest, "assemblyName") ?? string.Empty;

                    if (!isValidRulesetAssemblyName(assemblyName))
                        throw new InvalidDataException($@"Resource package manifest has an invalid assemblyName '{assemblyName}'.");

                    string mainPath = $@"{assemblyName}.dll";

                    if (manifest["mainAssembly"] is not JObject mainAssembly)
                        throw new InvalidDataException(@"Resource package manifest has no mainAssembly.");
                    if (getManifestString(mainAssembly, "path") != mainPath)
                        throw new InvalidDataException(@"Resource package manifest mainAssembly path does not match its assembly name.");

                    var expectedFiles = new List<(string path, long size, string sha256)>
                    {
                        (mainPath, getRequiredSize(mainAssembly, mainPath), getRequiredSha256(mainAssembly, mainPath)),
                    };

                    var cultures = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                    if (manifest["resources"] is not JArray resources)
                        throw new InvalidDataException(@"Resource package manifest resources is not an array.");

                    foreach (var token in resources)
                    {
                        if (token is not JObject resource)
                            throw new InvalidDataException(@"Resource package manifest resource entry is not an object.");

                        string? culture = getManifestString(resource, "culture");

                        if (culture == null || !culture_pattern.IsMatch(culture))
                            throw new InvalidDataException($@"Resource package manifest has an invalid culture '{culture}'.");
                        if (!cultures.Add(culture))
                            throw new InvalidDataException($@"Resource package manifest has a duplicate culture '{culture}'.");

                        string resourcePath = $@"{culture}/{assemblyName}.resources.dll";

                        if (getManifestString(resource, "path") != resourcePath)
                            throw new InvalidDataException(@"Resource package manifest resource path does not match its culture.");

                        expectedFiles.Add((resourcePath, getRequiredSize(resource, resourcePath), getRequiredSha256(resource, resourcePath)));
                    }

                    var expectedPaths = expectedFiles.Select(f => f.path).ToHashSet(StringComparer.Ordinal);
                    expectedPaths.Add(manifest_filename);

                    if (expectedPaths.Count != expectedFiles.Count + 1 || !expectedPaths.SetEquals(entriesByName.Keys))
                        throw new InvalidDataException(@"Resource package entries do not match its manifest.");

                    var files = new List<PendingRulesetFile>(expectedFiles.Count);
                    string? mainMd5 = null;

                    foreach (var (path, expectedSize, expectedSha256) in expectedFiles)
                    {
                        ZipArchiveEntry entry = entriesByName[path];

                        if (entry.Length != expectedSize)
                            throw new InvalidDataException($@"Resource package entry '{path}' size does not match its manifest.");

                        string stagedPath = $@"{stagingDirectory}/{path}";
                        long size;
                        string sha256;

                        using (var entryStream = entry.Open())
                            (size, sha256) = writeStagedFile(entryStream, stagedPath);

                        if (size != expectedSize || !string.Equals(sha256, expectedSha256, StringComparison.OrdinalIgnoreCase))
                            throw new InvalidDataException($@"Resource package entry '{path}' does not match its manifest hash.");

                        string fullStagedPath = RulesetStorage!.GetFullPath(stagedPath);

                        if (!hasPeHeader(fullStagedPath))
                            throw new InvalidDataException($@"Resource package entry '{path}' is not a PE assembly.");

                        if (path == mainPath)
                        {
                            string? actualAssemblyName = getRulesetAssemblyName(fullStagedPath);

                            if (!string.Equals(actualAssemblyName, assemblyName, StringComparison.Ordinal))
                                throw new InvalidDataException($@"Resource package main assembly name '{actualAssemblyName}' does not match '{assemblyName}'.");

                            using (var hashStream = File.OpenRead(fullStagedPath))
                                mainMd5 = hashStream.ComputeMD5Hash();

                            if (!string.IsNullOrEmpty(expectedHash) && !string.Equals(mainMd5, expectedHash, StringComparison.OrdinalIgnoreCase))
                                throw new InvalidDataException($@"Resource package main assembly does not match the expected hash ({mainMd5} != {expectedHash}).");
                        }

                        files.Add(new PendingRulesetFile
                        {
                            TargetPath = path,
                            StagedPath = stagedPath,
                            Size = size,
                            Sha256 = sha256,
                        });
                    }

                    var update = new PendingRulesetUpdate
                    {
                        AssemblyName = assemblyName,
                        StagingDirectory = stagingDirectory,
                        ExpectedHash = mainMd5,
                        PackageSha256 = packageSha256,
                        Files = files,
                        RemovedFiles = collectStaleResourceFiles(assemblyName, cultures),
                    };

                    if (!addPendingUpdate(update))
                    {
                        deleteStagingDirectory(stagingDirectory);
                        return false;
                    }

                    Logger.Log($@"[Ruleset] Staged ruleset resource package {assemblyName} ({files.Count} files) for installation on next launch.");
                    return true;
                }
            }
            catch
            {
                deleteStagingDirectory(stagingDirectory);
                throw;
            }
        }

        private string createStagingDirectory()
        {
            string stagingDirectory = $@"{staging_directory_name}/{Guid.NewGuid():N}";
            Directory.CreateDirectory(RulesetStorage!.GetFullPath(stagingDirectory));
            return stagingDirectory;
        }

        private void deleteStagingDirectory(string stagingDirectory)
        {
            if (RulesetStorage == null)
                return;

            try
            {
                RulesetStorage.DeleteDirectory(stagingDirectory);
            }
            catch (Exception e)
            {
                Logger.Log($@"[Ruleset] Could not delete ruleset staging directory {stagingDirectory}: {e.Message}");
            }
        }

        private (long size, string sha256) writeStagedFile(Stream source, string stagedPath)
        {
            string fullPath = RulesetStorage!.GetFullPath(stagedPath, true);

            using var target = File.Create(fullPath);
            using var sha256 = SHA256.Create();

            byte[] buffer = new byte[81920];
            long total = 0;
            int read;

            while ((read = source.Read(buffer, 0, buffer.Length)) > 0)
            {
                total += read;

                if (total > maximum_package_file_size)
                    throw new InvalidDataException($@"Ruleset package entry exceeds {maximum_package_file_size} bytes.");

                sha256.TransformBlock(buffer, 0, read, null, 0);
                target.Write(buffer, 0, read);
            }

            sha256.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
            return (total, Convert.ToHexStringLower(sha256.Hash ?? Array.Empty<byte>()));
        }

        private List<string> collectStaleResourceFiles(string assemblyName, HashSet<string> culturesInPackage)
        {
            var stale = new List<string>();

            foreach (string directory in RulesetStorage!.GetDirectories(@"."))
            {
                string culture = Path.GetFileName(directory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));

                if (string.IsNullOrEmpty(culture) || culture.StartsWith('.') || culturesInPackage.Contains(culture))
                    continue;

                string path = $@"{culture}/{assemblyName}.resources.dll";

                if (RulesetStorage.Exists(path))
                    stale.Add(path);
            }

            return stale;
        }

        private PendingRulesetUpdates loadPendingUpdates()
        {
            if (RulesetStorage == null || !RulesetStorage.Exists(pending_updates_filename))
                return new PendingRulesetUpdates();

            try
            {
                using var stream = RulesetStorage.GetStream(pending_updates_filename);
                using var reader = new StreamReader(stream);
                return deserializePendingUpdates(reader.ReadToEnd()) ?? new PendingRulesetUpdates();
            }
            catch (Exception e)
            {
                Logger.Error(e, @"Failed to read pending ruleset updates; discarding pending state.");
                return new PendingRulesetUpdates();
            }
        }

        private bool addPendingUpdate(PendingRulesetUpdate update)
        {
            if (RulesetStorage == null)
                return false;

            var pending = loadPendingUpdates();
            var superseded = pending.Updates.Where(u => string.Equals(u.AssemblyName, update.AssemblyName, StringComparison.OrdinalIgnoreCase)).ToList();

            pending.Updates.RemoveAll(u => string.Equals(u.AssemblyName, update.AssemblyName, StringComparison.OrdinalIgnoreCase));
            pending.Updates.Add(update);

            try
            {
                writePendingUpdates(RulesetStorage, pending);
            }
            catch (Exception e)
            {
                Logger.Error(e, @"Failed to record the pending ruleset update.");
                return false;
            }

            foreach (var old in superseded)
            {
                if (old.StagingDirectory != null)
                    deleteStagingDirectory(old.StagingDirectory);
            }

            return true;
        }

        private static void writePendingUpdates(Storage rulesetStorage, PendingRulesetUpdates pending)
        {
            string json = JsonConvert.SerializeObject(pending, Formatting.Indented);
            string temporaryPath = pending_updates_filename + @".tmp";

            using (var stream = rulesetStorage.GetStream(temporaryPath, FileAccess.Write, FileMode.Create))
            using (var writer = new StreamWriter(stream, new UTF8Encoding(false)))
                writer.Write(json);

            rulesetStorage.Move(temporaryPath, pending_updates_filename);
        }

        private static PendingRulesetUpdates? deserializePendingUpdates(string json)
        {
            try
            {
                var pending = JsonConvert.DeserializeObject<PendingRulesetUpdates>(json);

                if (pending == null || pending.Version != pending_updates_schema_version || pending.Updates == null)
                    return null;

                pending.Updates.RemoveAll(u => u == null);
                return pending;
            }
            catch (JsonException e)
            {
                Logger.Error(e, @"Failed to parse pending ruleset updates.");
                return null;
            }
        }

        private static void applyPendingRulesetUpdates(Storage rulesetStorage)
        {
            if (!rulesetStorage.Exists(pending_updates_filename))
                return;

            PendingRulesetUpdates? pending;

            try
            {
                using var stream = rulesetStorage.GetStream(pending_updates_filename);
                using var reader = new StreamReader(stream);
                pending = deserializePendingUpdates(reader.ReadToEnd());
            }
            catch (Exception e)
            {
                Logger.Error(e, @"Failed to read pending ruleset updates.");
                return;
            }

            if (pending == null)
            {
                Logger.Log(@"[Ruleset] The pending ruleset update file is invalid; ignoring it.", level: LogLevel.Error);
                return;
            }

            int originalCount = pending.Updates.Count;
            var remaining = new List<PendingRulesetUpdate>();

            foreach (var update in pending.Updates)
            {
                if (update == null)
                    continue;

                ApplyPendingResult result = applyPendingUpdate(rulesetStorage, update);

                if (result == ApplyPendingResult.Applied)
                {
                    try
                    {
                        rulesetStorage.DeleteDirectory(update.StagingDirectory);
                    }
                    catch (Exception e)
                    {
                        Logger.Log($@"[Ruleset] Could not delete applied ruleset staging directory {update.StagingDirectory}: {e.Message}");
                    }
                }
                else if (result == ApplyPendingResult.Retry)
                {
                    remaining.Add(update);
                }
                else
                {
                    try
                    {
                        rulesetStorage.DeleteDirectory(update.StagingDirectory);
                    }
                    catch
                    {
                        // best-effort cleanup of a discarded staging directory.
                    }
                }
            }

            try
            {
                if (remaining.Count == 0)
                    rulesetStorage.Delete(pending_updates_filename);
                else if (remaining.Count != originalCount)
                    writePendingUpdates(rulesetStorage, new PendingRulesetUpdates { Updates = remaining });
            }
            catch (Exception e)
            {
                Logger.Error(e, @"Failed to update the pending ruleset state.");
            }
        }

        private static ApplyPendingResult applyPendingUpdate(Storage rulesetStorage, PendingRulesetUpdate update)
        {
            string? validationError = validatePendingUpdate(rulesetStorage, update);

            if (validationError != null)
            {
                Logger.Log($@"[Ruleset] Discarding pending update for {update.AssemblyName}: {validationError}", level: LogLevel.Error);
                return ApplyPendingResult.Discard;
            }

            var appliedTargets = new List<(string target, string stagedPath, bool hadPrevious)>();
            var movedRemoved = new List<string>();

            try
            {
                foreach (var file in update.Files)
                {
                    string target = file.TargetPath;
                    string oldPath = target + replaced_ruleset_suffix;
                    bool hadPrevious = rulesetStorage.Exists(target);

                    // an installed assembly (or satellite) is likely loaded by this process and cannot be overwritten in place,
                    // but it can be renamed out of the way before moving the staged copy in. the old copy is cleaned up later.
                    rulesetStorage.GetFullPath(target, true);

                    if (hadPrevious)
                        rulesetStorage.Move(target, oldPath);

                    appliedTargets.Add((target, file.StagedPath, hadPrevious));
                    rulesetStorage.Move(file.StagedPath, target);
                }

                foreach (string removed in update.RemovedFiles)
                {
                    if (!rulesetStorage.Exists(removed))
                        continue;

                    rulesetStorage.Move(removed, removed + replaced_ruleset_suffix);
                    movedRemoved.Add(removed);
                }

                Logger.Log($@"[Ruleset] Installed ruleset {update.AssemblyName} ({update.Files.Count} files).");
                return ApplyPendingResult.Applied;
            }
            catch (Exception e)
            {
                Logger.Error(e, $@"Failed to apply pending ruleset update for {update.AssemblyName}; restoring previous files.");

                for (int i = appliedTargets.Count - 1; i >= 0; i--)
                {
                    var (target, stagedPath, hadPrevious) = appliedTargets[i];

                    try
                    {
                        if (rulesetStorage.Exists(target))
                        {
                            try
                            {
                                rulesetStorage.Move(target, stagedPath);
                            }
                            catch
                            {
                                rulesetStorage.Delete(target);
                            }
                        }

                        if (hadPrevious)
                            rulesetStorage.Move(target + replaced_ruleset_suffix, target);
                    }
                    catch (Exception rollbackException)
                    {
                        Logger.Error(rollbackException, $@"Failed to restore ruleset file {target} after a failed update.");
                    }
                }

                foreach (string removed in movedRemoved)
                {
                    try
                    {
                        rulesetStorage.Move(removed + replaced_ruleset_suffix, removed);
                    }
                    catch (Exception rollbackException)
                    {
                        Logger.Error(rollbackException, $@"Failed to restore ruleset file {removed} after a failed update.");
                    }
                }

                return ApplyPendingResult.Retry;
            }
        }

        private static string? validatePendingUpdate(Storage rulesetStorage, PendingRulesetUpdate update)
        {
            if (!isValidRulesetAssemblyName(update.AssemblyName))
                return @"invalid assembly name";
            if (!isValidStagingDirectory(update.StagingDirectory))
                return @"invalid staging directory";
            if (!rulesetStorage.ExistsDirectory(update.StagingDirectory))
                return @"staging directory is missing";
            if (update.Files == null || update.Files.Count == 0)
                return @"no files recorded";

            var targetPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var file in update.Files)
            {
                if (file == null || !isValidTargetPath(update.AssemblyName, file.TargetPath))
                    return @"invalid target path";
                if (!targetPaths.Add(file.TargetPath))
                    return @"duplicate target path";
                if (!string.Equals(file.StagedPath, $@"{update.StagingDirectory}/{file.TargetPath}", StringComparison.Ordinal))
                    return @"invalid staged path";
                if (!rulesetStorage.Exists(file.StagedPath))
                    return $@"staged file for {file.TargetPath} is missing";

                string fullPath;

                try
                {
                    fullPath = rulesetStorage.GetFullPath(file.StagedPath);
                }
                catch
                {
                    return @"invalid staged path";
                }

                if (!File.Exists(fullPath))
                    return $@"staged file for {file.TargetPath} is missing";

                if (new FileInfo(fullPath).Length != file.Size)
                    return $@"staged file for {file.TargetPath} has an unexpected size";

                string actualSha256;

                using (var stream = File.OpenRead(fullPath))
                    actualSha256 = stream.ComputeSHA2Hash();

                if (!string.Equals(actualSha256, file.Sha256, StringComparison.OrdinalIgnoreCase))
                    return $@"staged file for {file.TargetPath} does not match its recorded hash";
            }

            string mainPath = $@"{update.AssemblyName}.dll";
            var mainFile = update.Files.FirstOrDefault(f => f != null && f.TargetPath == mainPath);

            if (mainFile == null)
                return @"main assembly is missing";

            string mainFullPath = rulesetStorage.GetFullPath(mainFile.StagedPath);

            if (!isRulesetAssembly(mainFullPath))
                return @"staged main assembly is not a ruleset assembly";

            string? actualAssemblyName = getRulesetAssemblyName(mainFullPath);

            if (!string.Equals(actualAssemblyName, update.AssemblyName, StringComparison.Ordinal))
                return @"staged main assembly name does not match";

            if (!string.IsNullOrEmpty(update.ExpectedHash))
            {
                using var stream = File.OpenRead(mainFullPath);

                if (!string.Equals(stream.ComputeMD5Hash(), update.ExpectedHash, StringComparison.OrdinalIgnoreCase))
                    return @"staged main assembly does not match the expected hash";
            }

            if (update.RemovedFiles != null)
            {
                foreach (string removed in update.RemovedFiles)
                {
                    if (removed == null || !isValidTargetPath(update.AssemblyName, removed) || removed == mainPath)
                        return @"invalid removed file path";
                    if (targetPaths.Contains(removed))
                        return @"a removed file is also being installed";
                }
            }

            return null;
        }

        private static bool isValidRulesetAssemblyName(string? assemblyName)
            => !string.IsNullOrEmpty(assemblyName)
               && assemblyName.StartsWith($@"{ruleset_library_prefix}.", StringComparison.OrdinalIgnoreCase)
               && !assemblyName.Contains(@"Tests")
               && assemblyName.IndexOfAny(Path.GetInvalidFileNameChars()) < 0
               && !assemblyName.AsSpan().ContainsAny(path_separators);

        private static string? getRulesetAssemblyName(string path)
        {
            string? assemblyName;

            try
            {
                assemblyName = AssemblyName.GetAssemblyName(path).Name;
            }
            catch (Exception e)
            {
                Logger.Error(e, @"Could not read the ruleset assembly name.");
                return null;
            }

            if (!isValidRulesetAssemblyName(assemblyName))
            {
                Logger.Log($@"[Ruleset] The downloaded assembly ({assemblyName}) is not named like a ruleset, discarding.");
                return null;
            }

            return assemblyName;
        }

        private static bool isValidStagingDirectory(string? path)
        {
            if (string.IsNullOrEmpty(path))
                return false;

            string prefix = staging_directory_name + @"/";

            if (!path.StartsWith(prefix, StringComparison.Ordinal))
                return false;

            string name = path.Substring(prefix.Length);
            return name.Length > 0 && !name.Contains('/') && isSafePathSegment(name);
        }

        private static bool isValidTargetPath(string assemblyName, string? path)
        {
            if (string.IsNullOrEmpty(path))
                return false;
            if (path == $@"{assemblyName}.dll")
                return true;

            string[] parts = path.Split('/');
            return parts.Length == 2
                   && culture_pattern.IsMatch(parts[0])
                   && parts[1] == $@"{assemblyName}.resources.dll";
        }

        private static bool isSafeArchivePath(string path)
        {
            if (string.IsNullOrEmpty(path) || path.Length > 512)
                return false;

            return path.Split('/').All(isSafePathSegment);
        }

        private static bool isSafePathSegment(string segment)
        {
            if (string.IsNullOrEmpty(segment) || segment == @"." || segment == @"..")
                return false;

            foreach (char c in segment)
            {
                if (c < 0x20 || c == '/' || c == '\\' || c == ':' || c == '*' || c == '?' || c == '"' || c == '<' || c == '>' || c == '|')
                    return false;
            }

            return true;
        }

        private static string? getManifestString(JObject obj, string property)
            => obj.TryGetValue(property, out JToken? token) && token.Type == JTokenType.String ? token.Value<string>() : null;

        private static long? getManifestInt64(JObject obj, string property)
            => obj.TryGetValue(property, out JToken? token) && token.Type == JTokenType.Integer ? token.Value<long>() : null;

        private static long getRequiredSize(JObject obj, string path)
        {
            long? size = getManifestInt64(obj, "size");

            if (size is not > 0 || size > maximum_package_file_size)
                throw new InvalidDataException($@"Resource package manifest entry '{path}' has an invalid size.");

            return size.Value;
        }

        private static string getRequiredSha256(JObject obj, string path)
        {
            string? sha256 = getManifestString(obj, "sha256");

            if (sha256 == null || !sha256_pattern.IsMatch(sha256))
                throw new InvalidDataException($@"Resource package manifest entry '{path}' has an invalid sha256.");

            return sha256.ToLowerInvariant();
        }

        private static bool isZipArchive(string path)
        {
            try
            {
                using var stream = File.OpenRead(path);
                Span<byte> header = stackalloc byte[4];
                return stream.Read(header) == 4
                       && header[0] == (byte)'P' && header[1] == (byte)'K' && header[2] == 3 && header[3] == 4;
            }
            catch
            {
                return false;
            }
        }

        private static bool hasPeHeader(string path)
        {
            try
            {
                using var stream = File.OpenRead(path);
                Span<byte> header = stackalloc byte[2];
                return stream.Read(header) == 2 && header[0] == (byte)'M' && header[1] == (byte)'Z';
            }
            catch
            {
                return false;
            }
        }

        private const string replaced_ruleset_suffix = @".old";

        private static void deleteReplacedRulesets(Storage rulesetStorage)
        {
            try
            {
                foreach (string file in rulesetStorage.GetFiles(@".", $@"{ruleset_library_prefix}.*.dll{replaced_ruleset_suffix}"))
                    deleteReplacedFile(rulesetStorage, file);
            }
            catch (Exception e)
            {
                Logger.Log($@"[Ruleset] Could not enumerate replaced ruleset assemblies: {e.Message}");
            }

            try
            {
                foreach (string directory in rulesetStorage.GetDirectories(@"."))
                {
                    string name = Path.GetFileName(directory);

                    if (string.IsNullOrEmpty(name) || name.StartsWith('.'))
                        continue;

                    try
                    {
                        foreach (string file in rulesetStorage.GetFiles(directory, $@"{ruleset_library_prefix}.*.resources.dll{replaced_ruleset_suffix}"))
                            deleteReplacedFile(rulesetStorage, file);
                    }
                    catch (Exception e)
                    {
                        Logger.Log($@"[Ruleset] Could not clean replaced ruleset files in {directory}: {e.Message}");
                    }
                }
            }
            catch (Exception e)
            {
                Logger.Log($@"[Ruleset] Could not enumerate ruleset directories: {e.Message}");
            }
        }

        private static void deleteReplacedFile(Storage rulesetStorage, string file)
        {
            try
            {
                rulesetStorage.Delete(file);
            }
            catch (Exception e)
            {
                Logger.Log($@"[Ruleset] Could not delete replaced ruleset file {file}: {e.Message}");
            }
        }

        private static void deleteUnreferencedStagingDirectories(Storage rulesetStorage)
        {
            if (!rulesetStorage.ExistsDirectory(staging_directory_name))
                return;

            var referenced = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (rulesetStorage.Exists(pending_updates_filename))
            {
                try
                {
                    using var stream = rulesetStorage.GetStream(pending_updates_filename);
                    using var reader = new StreamReader(stream);
                    PendingRulesetUpdates? pending = deserializePendingUpdates(reader.ReadToEnd());

                    if (pending != null)
                    {
                        foreach (var update in pending.Updates)
                        {
                            if (update?.StagingDirectory != null && isValidStagingDirectory(update.StagingDirectory))
                                referenced.Add(update.StagingDirectory);
                        }
                    }
                }
                catch (Exception e)
                {
                    Logger.Error(e, @"Failed to read pending ruleset updates while cleaning staging directories.");
                }
            }

            try
            {
                foreach (string directory in rulesetStorage.GetDirectories(staging_directory_name))
                {
                    string normalized = directory.Replace('\\', '/');

                    if (referenced.Contains(normalized))
                        continue;

                    try
                    {
                        rulesetStorage.DeleteDirectory(directory);
                    }
                    catch (Exception e)
                    {
                        Logger.Log($@"[Ruleset] Could not delete unused ruleset staging directory {directory}: {e.Message}");
                    }
                }
            }
            catch (Exception e)
            {
                Logger.Error(e, @"Failed to enumerate ruleset staging directories.");
            }
        }

        /// <summary>
        /// Returns whether the file at the given path looks like a dll (a PE image with the DLL flag set).
        /// </summary>
        private static bool isRulesetAssembly(string path)
        {
            try
            {
                using var stream = File.OpenRead(path);
                using var reader = new BinaryReader(stream);

                // DOS header magic ("MZ").
                if (reader.ReadInt16() != 0x5A4D)
                    return false;

                // Offset of the PE signature, from the DOS header's e_lfanew field.
                stream.Seek(0x3C, SeekOrigin.Begin);
                int peOffset = reader.ReadInt32();

                if (peOffset < 0 || peOffset > stream.Length - 24)
                    return false;

                stream.Seek(peOffset, SeekOrigin.Begin);

                // PE signature.
                if (reader.ReadInt32() != 0x00004550)
                    return false;

                // Skip machine (2), number of sections (2), timestamp (4), pointer to symbol table (4),
                // number of symbols (4) and size of optional header (2) of the COFF header, to reach Characteristics.
                stream.Seek(18, SeekOrigin.Current);

                // IMAGE_FILE_DLL.
                return (reader.ReadUInt16() & 0x2000) != 0;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Enable or disable a ruleset in the store config, then persist.
        /// Enabling a ruleset also marks it as trusted (adds to <see cref="RulesetManagementConfig.KnownRulesets"/>).
        /// </summary>
        public void SetRulesetEnabled(RulesetInfo ruleset, bool enabled)
        {
            if (enabled)
            {
                Config.DisabledRulesets.RemoveAll(r => r.Equals(ruleset));

                if (!Config.KnownRulesets.Any(r => r.Equals(ruleset)))
                    Config.KnownRulesets.Add(ruleset.Clone());
            }
            else
            {
                if (!Config.DisabledRulesets.Any(r => r.Equals(ruleset)))
                    Config.DisabledRulesets.Add(ruleset.Clone());
            }

            SaveConfiguration();
        }

        /// <summary>
        /// Adds the ruleset to <see cref="DisabledRulesets"/> if not already present,
        /// or updates the existing entry with fresh metadata. Used during loading to
        /// ensure disabled/untrusted rulesets appear in <see cref="AllRulesets"/> for display.
        /// </summary>
        protected void AddOrUpdateDisabledRuleset(RulesetInfo ruleset)
        {
            var existing = Config.DisabledRulesets.FirstOrDefault(r => r.Equals(ruleset));

            if (existing != null)
            {
                existing.Name = ruleset.Name;
                existing.InstantiationInfo = ruleset.InstantiationInfo;
                existing.OnlineID = ruleset.OnlineID;
                existing.Available = ruleset.Available;
            }
            else
            {
                Config.DisabledRulesets.Add(ruleset.Clone());
            }
        }

        /// <summary>
        /// Marks a ruleset as broken by adding its filename to the configuration,
        /// records an error event, and persists the configuration.
        /// </summary>
        protected void MarkRulesetAsBroken(RulesetInfo rulesetInfo, Exception? exception, Assembly? assembly, string location)
        {
            if (!BrokenRulesetFilenames.Contains(location))
                BrokenRulesetFilenames.Add(location);

            if (exception != null)
                AddEvent(new RulesetErrorEvent(assembly, exception, location) { RulesetInfo = rulesetInfo.Clone() });

            SaveConfiguration();
        }

        /// <summary>
        /// Restores a previously broken ruleset: moves the <c>.dll.broken</c> file back
        /// to its original location and removes it from <see cref="BrokenRulesetFilenames"/>.
        /// </summary>
        public void TryRestoreBrokenRuleset(string location)
        {
            BrokenRulesetFilenames.Remove(location);

            SaveConfiguration();

            if (RulesetStorage == null)
                return;

            string brokenPath = Path.ChangeExtension(location, @".dll.broken");

            // A ruleset file with the same name exists or the "broken" file has gone.
            // We'd better not mess with them.
            if (RulesetStorage.Exists(location) || !RulesetStorage.Exists(brokenPath))
                return;

            try
            {
                RulesetStorage.Move(brokenPath, location);
            }
            catch (Exception e)
            {
                Logger.Error(e, @"Failed to rename the broken ruleset file.");
            }
        }

        /// <summary>
        /// Removes configuration entries of rulesets which were not resolved during this launch, and broken
        /// ruleset records whose files have disappeared, so that stale entries don't accumulate (or show
        /// duplicated rows). Presence is recorded by <see cref="SetRulesetInfo"/> for every resolved ruleset,
        /// regardless of whether it ends up loaded or disabled.
        /// </summary>
        protected void PruneStaleConfigEntries()
        {
            Config.KnownRulesets.RemoveAll(r => !presentRulesetNames.Contains(r.ShortName));
            Config.DisabledRulesets.RemoveAll(r => !presentRulesetNames.Contains(r.ShortName));

            if (RulesetStorage != null)
            {
                Config.BrokenRulesetFilenames.RemoveAll(name =>
                    !RulesetStorage.Exists(name) && !RulesetStorage.Exists(Path.ChangeExtension(name, @".dll.broken")));
            }
        }

        /// <summary>
        /// Retrieve a ruleset using a known ID.
        /// </summary>
        /// <param name="id">The ruleset's internal ID.</param>
        /// <returns>A ruleset, if available, else null.</returns>
        public RulesetInfo? GetRuleset(int id) => AvailableRulesets.FirstOrDefault(r => r.OnlineID == id);

        /// <summary>
        /// Retrieve a ruleset using a known short name.
        /// </summary>
        /// <param name="shortName">The ruleset's short name.</param>
        /// <returns>A ruleset, if available, else null.</returns>
        public RulesetInfo? GetRuleset(string shortName) => AvailableRulesets.FirstOrDefault(r => r.ShortName == shortName);

        protected Assembly? GetUnderlyingAssembly(RulesetInfo ruleset)
            => Events.OfType<RulesetLoadEvent>()
                     .FirstOrDefault(r => ruleset.Equals(r.RulesetInfo))?
                     .Assembly;

        public bool PresentRulesetExternally(RulesetInfo ruleset)
        {
            var sourceEvent = Events.OfType<RulesetLoadEvent>()
                                    .FirstOrDefault(r => ruleset.Equals(r.RulesetInfo));
            string? location = sourceEvent?.Location;
            if (location == null) return false;

            return RulesetStorage?.PresentFileExternally(location) ?? false;
        }

        /// <summary>
        /// Records a ruleset loading event and raises the corresponding event handler.
        /// </summary>
        /// <param name="e">The event to record.</param>
        protected void AddEvent(RulesetEvent e)
        {
            events.Add(e);

            switch (e)
            {
                case RulesetLoadEvent loadEvent:
                    Logger.Log($"[Ruleset] Loaded new ruleset from {loadEvent.Location}.");
                    OnLoaded?.Invoke(loadEvent);
                    break;

                case RulesetErrorEvent errorEvent:
                    string finalName = errorEvent.RulesetInfo?.Name
                                       ?? errorEvent.Assembly?.GetName().Name!.Split('.').Last()
                                       ?? @"<unknown>";

                    Logger.Log($"[Ruleset] An issue with ruleset \"{finalName}\" occurred.", level: LogLevel.Error);
                    if (errorEvent.Exception != null)
                        Logger.Log(errorEvent.Exception.ToString());

                    OnError?.Invoke(errorEvent);
                    break;
            }
        }

        /// <summary>
        /// Associates any recorded events for the specified assembly with the given <see cref="RulesetInfo"/>.
        /// </summary>
        /// <param name="assembly">The assembly whose events should be associated.</param>
        /// <param name="rulesetInfo">The loaded ruleset info to attach.</param>
        protected void SetRulesetInfo(Assembly assembly, RulesetInfo rulesetInfo)
        {
            presentRulesetNames.Add(rulesetInfo.ShortName);

            foreach (RulesetEvent evt in events.Where(evt => evt.Assembly == assembly && evt.RulesetInfo == null))
            {
                evt.RulesetInfo = rulesetInfo;
                Logger.Log($@"Updating ruleset event entry: {evt.Location} <=> {rulesetInfo.Name}");
            }
        }

        private Assembly? resolveRulesetDependencyAssembly(object? sender, ResolveEventArgs args)
        {
            var asm = new AssemblyName(args.Name);

            // the requesting assembly may be located out of the executable's base directory, thus requiring manual resolving of its dependencies.
            // this attempts resolving the ruleset dependencies on game core and framework assemblies by returning assemblies with the same assembly name
            // already loaded in the AppDomain.
            var domainAssembly = AppDomain.CurrentDomain.GetAssemblies()
                                          // Given name is always going to be equally-or-more qualified than the assembly name.
                                          .Where(a =>
                                          {
                                              string? name = a.GetName().Name;
                                              if (name == null)
                                                  return false;

                                              return args.Name.Contains(name, StringComparison.Ordinal);
                                          }).MaxBy(a => a.GetName().Version);

            if (domainAssembly != null)
                return domainAssembly;

            return LoadedAssemblies.Keys.FirstOrDefault(a => a.FullName == asm.FullName);
        }

        private void loadFromAppDomain()
        {
            foreach (var ruleset in AppDomain.CurrentDomain.GetAssemblies())
            {
                string? rulesetName = ruleset.GetName().Name;

                if (rulesetName == null)
                    continue;

                if (!rulesetName.StartsWith(ruleset_library_prefix, StringComparison.InvariantCultureIgnoreCase) || rulesetName.Contains(@"Tests"))
                    continue;

                addRuleset(ruleset, RulesetSource.Builtin, ruleset.Location);
            }
        }

        private void loadUserRulesets(Storage rulesetStorage)
        {
            var rulesets = rulesetStorage.GetFiles(@".", @$"{ruleset_library_prefix}.*.dll");

            foreach (string? ruleset in rulesets.Where(f => !f.Contains(@"Tests") && !f.EndsWith(@".resources.dll", StringComparison.OrdinalIgnoreCase)))
            {
                var assembly = loadRulesetFromFile(rulesetStorage.GetFullPath(ruleset), RulesetSource.User);
                if (assembly != null)
                    UserRulesetAssemblies.Add(assembly);
            }
        }

        private void loadFromDisk()
        {
            try
            {
                string[] files = Directory.GetFiles(RuntimeInfo.StartupDirectory, @$"{ruleset_library_prefix}.*.dll");

                foreach (string file in files.Where(f => !Path.GetFileName(f).Contains("Tests") && !Path.GetFileName(f).EndsWith(@".resources.dll", StringComparison.OrdinalIgnoreCase)))
                    loadRulesetFromFile(file, RulesetSource.Builtin);
            }
            catch (Exception e)
            {
                Logger.Error(e, $"Could not load rulesets from directory {RuntimeInfo.StartupDirectory}");
            }
        }

        private Assembly? loadRulesetFromFile(string file, RulesetSource source)
        {
            string filename = Path.GetFileNameWithoutExtension(file);

            if (LoadedAssemblies.Values.Any(t => Path.GetFileNameWithoutExtension(t.Assembly.Location) == filename))
                return null;

            try
            {
                var assembly = Assembly.LoadFrom(file);
                addRuleset(assembly, source, file);
                return assembly;
            }
            catch (Exception e)
            {
                AddEvent(new RulesetErrorEvent(null, e, file));
            }

            return null;
        }

        private void addRuleset(Assembly assembly, RulesetSource source, string location)
        {
            if (LoadedAssemblies.ContainsKey(assembly))
                return;

            // the same assembly may be loaded twice in the same AppDomain (currently a thing in certain Rider versions https://youtrack.jetbrains.com/issue/RIDER-48799).
            // as a failsafe, also compare by FullName.
            if (LoadedAssemblies.Any(a => a.Key.FullName == assembly.FullName))
                return;

            try
            {
                LoadedAssemblies[assembly] = assembly.GetTypes().First(t => t.IsPublic && t.IsSubclassOf(typeof(Ruleset)));
                AddEvent(new RulesetLoadEvent(assembly, source, location));
            }
            catch (Exception e)
            {
                AddEvent(new RulesetErrorEvent(assembly, e, location));
            }
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected void Dispose(bool disposing)
        {
            AppDomain.CurrentDomain.AssemblyResolve -= resolveRulesetDependencyAssembly;
        }

        public static void LogRulesetFailure(RulesetInfo ruleset, Exception e) => logRulesetFailure(ruleset.Name, e);

        private static void logRulesetFailure(string name, Exception exception)
        {
            Logger.Log($"An issue with ruleset \"{name}\" occurred. Please check for an update from the developer.", level: LogLevel.Error);
            Logger.Log(exception.ToString());
        }

        #region Implementation of IRulesetStore

        IRulesetInfo? IRulesetStore.GetRuleset(int id) => GetRuleset(id);
        IRulesetInfo? IRulesetStore.GetRuleset(string shortName) => GetRuleset(shortName);
        IEnumerable<IRulesetInfo> IRulesetStore.AvailableRulesets => AvailableRulesets;

        #endregion
    }

    internal enum ApplyPendingResult
    {
        Applied,
        Retry,
        Discard,
    }

    internal sealed class PendingRulesetUpdates
    {
        public int Version { get; set; } = 1;

        public List<PendingRulesetUpdate> Updates { get; set; } = new List<PendingRulesetUpdate>();
    }

    internal sealed class PendingRulesetUpdate
    {
        public string AssemblyName { get; set; } = string.Empty;

        public string StagingDirectory { get; set; } = string.Empty;

        public string? ExpectedHash { get; set; }

        public string? PackageSha256 { get; set; }

        public List<PendingRulesetFile> Files { get; set; } = new List<PendingRulesetFile>();

        public List<string> RemovedFiles { get; set; } = new List<string>();
    }

    internal sealed class PendingRulesetFile
    {
        public string TargetPath { get; set; } = string.Empty;

        public string StagedPath { get; set; } = string.Empty;

        public long Size { get; set; }

        public string Sha256 { get; set; } = string.Empty;
    }

    /// <summary>
    /// Represents an event entry during ruleset setup.
    /// </summary>
    public class RulesetEvent
    {
        /// <summary>
        /// The assembly that produced this event, if any.
        /// </summary>
        public Assembly? Assembly { get; init; }

        /// <summary>
        /// The ruleset info associated with this event. Populated after a ruleset is successfully resolved.
        /// </summary>
        public RulesetInfo? RulesetInfo { get; set; }

        /// <summary>
        /// The file system location relevant to this event (e.g. the loaded DLL path).
        /// </summary>
        public string Location { get; set; } = string.Empty;
    }

    /// <inheritdoc />
    /// <summary>
    /// A new ruleset was loaded into the ruleset store.
    /// </summary>
    public class RulesetLoadEvent : RulesetEvent
    {
        /// <summary>
        /// The location of the ruleset (builtin or user provided).
        /// </summary>
        public RulesetSource Source { get; init; }

        public RulesetLoadEvent(Assembly assembly, RulesetSource source, string location)
        {
            Assembly = assembly;
            Source = source;
            Location = location;
        }
    }

    /// <inheritdoc />
    /// <summary>
    /// An error was occured while loading the ruleset assembly.
    /// </summary>
    public class RulesetErrorEvent : RulesetEvent
    {
        public Exception? Exception { get; init; }

        public RulesetErrorEvent(Assembly? assembly, Exception? exception, string location)
        {
            Assembly = assembly;
            Exception = exception;
            Location = location;
        }
    }

    public enum RulesetSource
    {
        /// <summary>
        /// The ruleset is loaded from the installation directory or AppDomain.
        /// </summary>
        Builtin,

        /// <summary>
        /// The ruleset is loaded from the "rulesets" directory.
        /// </summary>
        User,
    }
}
