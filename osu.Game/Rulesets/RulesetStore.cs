// Copyright (c) ppy Pty Ltd <contact@ppy.sh> & GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE & LICENCE-OSU file in the repository root for full licence text.

using System;
using System.Buffers;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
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
        private const int pending_updates_schema_version = 1;
        private const long maximum_ruleset_file_size = 64 * 1024 * 1024;
        private const string embedded_satellite_resource_marker = @".satellites.";

        private static readonly SearchValues<char> path_separators = SearchValues.Create(@"/\");

        static RulesetStore()
        {
            // localized satellite assemblies of custom rulesets are embedded in the main ruleset assembly
            // as manifest resources and resolved on demand instead of being loaded from culture directories.
            AssemblyLoadContext.Default.Resolving += resolveEmbeddedRulesetSatellite;
        }

        private readonly Lock installLock = new Lock();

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
        /// Stages a downloaded ruleset assembly for installation on the next launch, replacing any installed copy of
        /// the same assembly. Localized satellite assemblies are embedded in the main assembly and need no separate
        /// files. The published size, SHA-256 and assembly MD5 are verified here before anything is staged.
        /// </summary>
        /// <param name="downloadedPath">The local path of the downloaded dll file.</param>
        /// <param name="expectedHash">The MD5 hash the ruleset assembly must have, if known.</param>
        /// <param name="expectedSha256">The SHA-256 hash the downloaded file must have, if known.</param>
        /// <param name="expectedSize">The expected size in bytes of the downloaded file, if known.</param>
        /// <returns>Whether the assembly was staged for installation on next launch.</returns>
        public bool TryInstallRulesetDll(string downloadedPath, string? expectedHash = null, string? expectedSha256 = null, long? expectedSize = null)
        {
            if (RulesetStorage == null)
                return false;

            lock (installLock)
            {
                try
                {
                    if (expectedSize is long size)
                    {
                        long actualSize = new FileInfo(downloadedPath).Length;

                        if (actualSize != size)
                        {
                            Logger.Log($@"[Ruleset] The downloaded ruleset file does not match the expected size ({actualSize} != {size}), discarding.");
                            return false;
                        }
                    }

                    if (!string.IsNullOrEmpty(expectedSha256))
                    {
                        string actualSha256;
                        using (var stream = File.OpenRead(downloadedPath))
                            actualSha256 = stream.ComputeSHA2Hash();

                        if (!string.Equals(actualSha256, expectedSha256, StringComparison.OrdinalIgnoreCase))
                        {
                            Logger.Log($@"[Ruleset] The downloaded ruleset file does not match the expected SHA-256 ({actualSha256} != {expectedSha256}), discarding.");
                            return false;
                        }
                    }

                    return stageSingleAssembly(downloadedPath, expectedHash);
                }
                catch (Exception e)
                {
                    Logger.Error(e, @"Failed to stage the ruleset assembly for installation.");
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
                    Size = size,
                    Sha256 = sha256,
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

                if (total > maximum_ruleset_file_size)
                    throw new InvalidDataException($@"Ruleset assembly exceeds {maximum_ruleset_file_size} bytes.");

                sha256.TransformBlock(buffer, 0, read, null, 0);
                target.Write(buffer, 0, read);
            }

            sha256.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
            return (total, Convert.ToHexStringLower(sha256.Hash ?? Array.Empty<byte>()));
        }

        /// <summary>
        /// Moves satellite assemblies left behind by the former resource package flow out of the way so the
        /// runtime resolves localized resources from the embedded satellites of the single main assembly instead.
        /// </summary>
        private static void moveAsideLegacySatellites(Storage rulesetStorage, string assemblyName)
        {
            try
            {
                foreach (string directory in rulesetStorage.GetDirectories(@"."))
                {
                    string culture = Path.GetFileName(directory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));

                    if (string.IsNullOrEmpty(culture) || culture.StartsWith('.'))
                        continue;

                    string path = $@"{culture}/{assemblyName}.resources.dll";

                    if (!rulesetStorage.Exists(path))
                        continue;

                    try
                    {
                        rulesetStorage.Move(path, path + replaced_ruleset_suffix);
                    }
                    catch (Exception e)
                    {
                        Logger.Log($@"[Ruleset] Could not move aside legacy satellite assembly {path}: {e.Message}");
                    }
                }
            }
            catch (Exception e)
            {
                Logger.Log($@"[Ruleset] Could not enumerate ruleset directories for legacy satellite cleanup: {e.Message}");
            }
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
                if (isValidStagingDirectory(old.StagingDirectory))
                    deleteStagingDirectory(old.StagingDirectory);
            }

            return true;
        }

        private static void writePendingUpdates(Storage rulesetStorage, PendingRulesetUpdates pending)
        {
            string json = JsonConvert.SerializeObject(pending, Formatting.Indented);
            const string temporaryPath = pending_updates_filename + @".tmp";

            using (var stream = rulesetStorage.GetStream(temporaryPath, FileAccess.Write, FileMode.Create))
            using (var writer = new StreamWriter(stream, new UTF8Encoding(false)))
                writer.Write(json);

            rulesetStorage.Move(temporaryPath, pending_updates_filename);
        }

        private static PendingRulesetUpdates? deserializePendingUpdates(string json)
        {
            try
            {
                var root = JObject.Parse(json);

                if (root[nameof(PendingRulesetUpdates.Version)] is not { Type: JTokenType.Integer } versionToken
                    || versionToken.Value<int>() != pending_updates_schema_version)
                    return null;

                if (root[nameof(PendingRulesetUpdates.Updates)] is not JArray updates)
                    return null;

                // json.net can populate nulls despite non-nullable annotations; reject such files up front so
                // the in-memory model keeps its non-null guarantees.
                foreach (JToken token in updates)
                {
                    if (token is not JObject update
                        || update[nameof(PendingRulesetUpdate.AssemblyName)]?.Type != JTokenType.String
                        || update[nameof(PendingRulesetUpdate.StagingDirectory)]?.Type != JTokenType.String
                        || update[nameof(PendingRulesetUpdate.Sha256)]?.Type != JTokenType.String
                        || update[nameof(PendingRulesetUpdate.Size)]?.Type != JTokenType.Integer
                        || update[nameof(PendingRulesetUpdate.ExpectedHash)] is { Type: not JTokenType.Null and not JTokenType.String })
                        return null;
                }

                return root.ToObject<PendingRulesetUpdates>();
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
                    if (!isValidStagingDirectory(update.StagingDirectory))
                        continue;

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

            string target = $@"{update.AssemblyName}.dll";
            string stagedPath = $@"{update.StagingDirectory}/{target}";
            string oldPath = target + replaced_ruleset_suffix;

            try
            {
                bool hadPrevious = rulesetStorage.Exists(target);

                // an installed assembly is likely loaded by this process and cannot be overwritten in place,
                // but it can be renamed out of the way before moving the staged copy in. the old copy is cleaned up later.
                rulesetStorage.GetFullPath(target, true);

                if (hadPrevious)
                    rulesetStorage.Move(target, oldPath);

                try
                {
                    rulesetStorage.Move(stagedPath, target);
                }
                catch
                {
                    if (hadPrevious)
                        rulesetStorage.Move(oldPath, target);

                    throw;
                }

                moveAsideLegacySatellites(rulesetStorage, update.AssemblyName);
                Logger.Log($@"[Ruleset] Installed ruleset {update.AssemblyName}.");
                return ApplyPendingResult.Applied;
            }
            catch (Exception e)
            {
                Logger.Error(e, $@"Failed to apply pending ruleset update for {update.AssemblyName}.");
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

            string stagedPath = $@"{update.StagingDirectory}/{update.AssemblyName}.dll";

            if (!rulesetStorage.Exists(stagedPath))
                return @"staged assembly is missing";

            string fullPath;

            try
            {
                fullPath = rulesetStorage.GetFullPath(stagedPath);
            }
            catch
            {
                return @"invalid staged path";
            }

            if (!File.Exists(fullPath))
                return @"staged assembly is missing";

            if (new FileInfo(fullPath).Length != update.Size)
                return @"staged assembly has an unexpected size";

            string actualSha256;
            using (var stream = File.OpenRead(fullPath))
                actualSha256 = stream.ComputeSHA2Hash();

            if (!string.Equals(actualSha256, update.Sha256, StringComparison.OrdinalIgnoreCase))
                return @"staged assembly does not match its recorded hash";

            if (!isRulesetAssembly(fullPath))
                return @"staged file is not a ruleset assembly";

            string? actualAssemblyName = getRulesetAssemblyName(fullPath);

            if (!string.Equals(actualAssemblyName, update.AssemblyName, StringComparison.Ordinal))
                return @"staged assembly name does not match";

            if (!string.IsNullOrEmpty(update.ExpectedHash))
            {
                using var stream = File.OpenRead(fullPath);

                if (!string.Equals(stream.ComputeMD5Hash(), update.ExpectedHash, StringComparison.OrdinalIgnoreCase))
                    return @"staged assembly does not match the expected hash";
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

            const string prefix = staging_directory_name + @"/";

            if (!path.StartsWith(prefix, StringComparison.Ordinal))
                return false;

            string name = path.Substring(prefix.Length);
            return name.Length > 0 && !name.Contains('/') && isSafePathSegment(name);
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
                            if (isValidStagingDirectory(update.StagingDirectory))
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

        /// <summary>
        /// Resolves localized satellite assemblies embedded in custom ruleset main assemblies as manifest resources
        /// named <c>&lt;AssemblyName&gt;.satellites.&lt;culture&gt;</c>.
        /// </summary>
        private static Assembly? resolveEmbeddedRulesetSatellite(AssemblyLoadContext context, AssemblyName name)
        {
            string? assemblyName = name.Name;
            string? culture = name.CultureName;

            if (string.IsNullOrEmpty(assemblyName) || !assemblyName.EndsWith(@".resources", StringComparison.OrdinalIgnoreCase) || string.IsNullOrEmpty(culture))
                return null;

            string mainAssemblyName = assemblyName[..^@".resources".Length];

            // only custom ruleset assemblies are handled here; other dependencies keep using the existing resolution path.
            if (!mainAssemblyName.StartsWith($@"{ruleset_library_prefix}.", StringComparison.OrdinalIgnoreCase) || mainAssemblyName.Contains(@"Tests"))
                return null;

            var mainAssembly = context.Assemblies.FirstOrDefault(a => string.Equals(a.GetName().Name, mainAssemblyName, StringComparison.OrdinalIgnoreCase));

            if (mainAssembly == null)
                return null;

            try
            {
                string expectedResourceName = $@"{mainAssemblyName}{embedded_satellite_resource_marker}{culture}";
                string? resourceName = mainAssembly.GetManifestResourceNames()
                                                   .FirstOrDefault(n => string.Equals(n, expectedResourceName, StringComparison.OrdinalIgnoreCase));

                if (resourceName == null)
                    return null;

                using var stream = mainAssembly.GetManifestResourceStream(resourceName);

                if (stream == null)
                    return null;

                return context.LoadFromStream(stream);
            }
            catch (Exception e)
            {
                Logger.Error(e, $@"Failed to load embedded satellite assembly for {assemblyName} ({culture}).");
                return null;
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
