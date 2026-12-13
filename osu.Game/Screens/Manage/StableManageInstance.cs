// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using osu.Game.Extensions;
using osu.Game.IO.Legacy;

namespace osu.Game.Screens.Manage
{
    /// <summary>
    /// An osu!stable installation, read from its directory layout.
    /// </summary>
    /// <remarks>
    /// osu!stable keeps its beatmaps, skins and replays as plain files (or archives) rather than in a database, so
    /// everything shown here is parsed from disk. Nothing is written into the installation unless the user asks for it.
    /// </remarks>
    public class StableManageInstance : ManageInstance
    {
        private const string collection_database_filename = @"collection.db";
        private const string replays_directory = @"Data/r";

        private readonly Lazy<string> songsPath;
        private readonly Lazy<string?> settingsPath;

        private Dictionary<string, string>? beatmapLookup;

        public StableManageInstance(string path)
            : base(ManageInstanceKind.Stable, path)
        {
            songsPath = new Lazy<string>(locateSongsPath);
            settingsPath = new Lazy<string?>(locateSettingsPath);
        }

        private string songsDirectory => songsPath.Value;

        private string skinsDirectory => System.IO.Path.Combine(Path, @"Skins");

        private string replaysDirectory => System.IO.Path.Combine(Path, replays_directory);

        private string collectionsFile => System.IO.Path.Combine(Path, collection_database_filename);

        /// <summary>
        /// Whether the directory looks like an osu!stable installation (or at least like part of one).
        /// </summary>
        public static bool IsUsableRoot(string path)
        {
            if (!Directory.Exists(path))
                return false;

            try
            {
                if (Directory.GetFiles(path, @"osu!.*.cfg").Length > 0)
                    return true;

                return Directory.Exists(System.IO.Path.Combine(path, @"Songs"))
                       || Directory.Exists(System.IO.Path.Combine(path, @"Skins"));
            }
            catch (Exception)
            {
                return false;
            }
        }

        public override Task<ManageStatistics> LoadStatisticsAsync(IProgress<ManageStatistics>? progress, CancellationToken cancellationToken) => Task.Run(() =>
        {
            var statistics = new ManageStatistics
            {
                ClientVersion = RunningClientVersion ?? ManageInstallVersion.GetClientVersion(Path),
            };

            progress?.Report(statistics);

            (int sets, int difficulties) = countBeatmaps(cancellationToken);

            statistics.BeatmapSets = sets;
            statistics.Difficulties = difficulties;
            progress?.Report(statistics);

            statistics.Skins = enumerateSkins().Count;
            progress?.Report(statistics);

            statistics.Collections = readCollections().Count;
            progress?.Report(statistics);

            statistics.Replays = enumerateReplayFiles().Count;
            progress?.Report(statistics);

            statistics.Rulesets = enumerateRulesets().Count;
            progress?.Report(statistics);

            cancellationToken.ThrowIfCancellationRequested();

            statistics.StorageBytes = ManageFileSystem.DirectorySize(songsDirectory, cancellationToken)
                                      + ManageFileSystem.DirectorySize(skinsDirectory, cancellationToken)
                                      + ManageFileSystem.DirectorySize(replaysDirectory, cancellationToken);

            progress?.Report(statistics);

            statistics.IsComplete = true;
            return statistics;
        }, cancellationToken);

        public override Task<List<ManageBeatmapSetEntry>> LoadBeatmapSetsAsync(CancellationToken cancellationToken) => Task.Run(() =>
        {
            var result = new List<ManageBeatmapSetEntry>();
            var lookup = new Dictionary<string, string>(StringComparer.Ordinal);

            foreach (string directory in enumerateBeatmapDirectories(songsPath.Value))
            {
                cancellationToken.ThrowIfCancellationRequested();

                string folder = System.IO.Path.GetFileName(directory.TrimEnd(System.IO.Path.DirectorySeparatorChar));
                var difficulties = new List<ManageDifficultyEntry>();
                int onlineId = -1;

                foreach (string file in safeGetFiles(directory, @"*.osu").OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
                {
                    StableBeatmapHeader header = StableBeatmapHeader.Read(file);

                    if (onlineId < 0 && header.BeatmapSetID > 0)
                        onlineId = header.BeatmapSetID;

                    string md5 = computeMd5(file);
                    string mapper = header.Creator;

                    if (md5.Length > 0)
                        lookup[md5] = $@"{header.Artist} - {header.Title} [{header.DifficultyName}]";

                    difficulties.Add(new ManageDifficultyEntry
                    {
                        Key = System.IO.Path.GetRelativePath(directory, file),
                        OnlineID = header.BeatmapID,
                        DifficultyName = header.DifficultyName,
                        MD5Hash = md5,
                        RulesetShortName = header.RulesetShortName,
                        Mapper = mapper,
                        Hidden = false,
                        SearchText = ManageEntry.JoinSearchText(header.DifficultyName, mapper, header.RulesetShortName),
                    });
                }

                if (difficulties.Count == 0)
                    continue;

                StableBeatmapHeader first = StableBeatmapHeader.Read(safeGetFiles(directory, @"*.osu")[0]);

                result.Add(new ManageBeatmapSetEntry
                {
                    Key = System.IO.Path.GetRelativePath(songsPath.Value, directory),
                    DisplayID = onlineId > 0 ? onlineId.ToString(CultureInfo.InvariantCulture) : folderId(folder),
                    OnlineID = onlineId,
                    Title = first.Title.Length > 0 ? first.Title : folder,
                    Artist = first.Artist,
                    Difficulties = difficulties,
                    SearchText = ManageEntry.JoinSearchText(
                        first.Title,
                        first.Artist,
                        folder,
                        onlineId > 0 ? onlineId.ToString(CultureInfo.InvariantCulture) : null,
                        string.Join(' ', difficulties.Select(d => d.SearchText))),
                });
            }

            beatmapLookup = lookup;

            result.Sort((a, b) => string.Compare(a.Title, b.Title, StringComparison.OrdinalIgnoreCase));
            return result;
        }, cancellationToken);

        public override Task<List<ManageSkinEntry>> LoadSkinsAsync(CancellationToken cancellationToken) => Task.Run(() =>
        {
            var result = new List<ManageSkinEntry>();

            foreach (StableSkin skin in enumerateSkins())
            {
                cancellationToken.ThrowIfCancellationRequested();

                result.Add(new ManageSkinEntry
                {
                    Key = skin.Key,
                    Name = skin.Name,
                    Creator = skin.Author,
                    BuiltIn = false,
                    SearchText = ManageEntry.JoinSearchText(skin.Name, skin.Author),
                });
            }

            result.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
            return result;
        }, cancellationToken);

        public override async Task<List<ManageCollectionEntry>> LoadCollectionsAsync(CancellationToken cancellationToken)
        {
            await ensureBeatmapLookupAsync(cancellationToken).ConfigureAwait(false);

            var result = new List<ManageCollectionEntry>();

            foreach (StableCollection collection in readCollections())
            {
                cancellationToken.ThrowIfCancellationRequested();

                var beatmaps = collection.Hashes.Select(h => new ManageCollectionBeatmapEntry
                {
                    Hash = h,
                    Description = beatmapLookup?.TryGetValue(h, out string? description) == true ? description : h,
                }).ToList();

                result.Add(new ManageCollectionEntry
                {
                    Key = collection.Name,
                    Name = collection.Name,
                    Beatmaps = beatmaps,
                    BeatmapCount = collection.Hashes.Count,
                    SearchText = ManageEntry.JoinSearchText(collection.Name, beatmaps.Count.ToString(CultureInfo.InvariantCulture), string.Join(' ', beatmaps.Select(b => b.Description))),
                });
            }

            result.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
            return result;
        }

        public override async Task<List<ManageScoreEntry>> LoadScoresAsync(CancellationToken cancellationToken)
        {
            await ensureBeatmapLookupAsync(cancellationToken).ConfigureAwait(false);

            var result = new List<ManageScoreEntry>();

            foreach (string file in enumerateReplayFiles())
            {
                cancellationToken.ThrowIfCancellationRequested();

                StableReplayHeader header = StableReplayHeader.Read(file);
                string description = beatmapLookup?.TryGetValue(header.BeatmapHash, out string? d) == true ? d : header.BeatmapHash;

                result.Add(new ManageScoreEntry
                {
                    Key = System.IO.Path.GetFileName(file),
                    BeatmapName = description,
                    DifficultyName = string.Empty,
                    Player = header.Player,
                    RulesetShortName = header.RulesetShortName,
                    Date = safeLastWriteTime(file),
                    SearchText = ManageEntry.JoinSearchText(description, header.Player),
                });
            }

            result.Sort((a, b) => b.Date.CompareTo(a.Date));
            return result;
        }

        public override Task<List<ManageRulesetEntry>> LoadRulesetsAsync(CancellationToken cancellationToken) => Task.Run(() =>
        {
            var result = new List<ManageRulesetEntry>();

            foreach (string file in enumerateRulesets())
            {
                cancellationToken.ThrowIfCancellationRequested();

                string name = System.IO.Path.GetFileNameWithoutExtension(file);
                string shortName = rulesetShortNameFromAssembly(name) ?? name;

                result.Add(new ManageRulesetEntry
                {
                    Key = name,
                    ShortName = shortName,
                    Name = name,
                    Version = getFileVersion(file),
                    OnlineID = rulesetOnlineId(shortName),
                    Enabled = true,
                    CanToggle = false,
                    SearchText = ManageEntry.JoinSearchText(name, shortName),
                });
            }

            result.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
            return result;
        }, cancellationToken);

        public override Task<List<ManageSettingEntry>> LoadSettingsAsync(CancellationToken cancellationToken) => Task.Run(() =>
        {
            string? path = settingsPath.Value;

            if (path == null)
                return new List<ManageSettingEntry>();

            return ManageIniFile.Read(path)
                                .Select(entry => new ManageSettingEntry
                                {
                                    Key = entry.Section.Length > 0 ? $@"{entry.Section}.{entry.Key}" : entry.Key,
                                    Section = entry.Section,
                                    Name = entry.Key,
                                    Value = entry.Value,
                                    Type = ManageSettingEntry.InferType(entry.Value),
                                    SearchText = ManageEntry.JoinSearchText(entry.Section, entry.Key, entry.Value),
                                })
                                .OrderBy(s => s.Section, StringComparer.OrdinalIgnoreCase)
                                .ThenBy(s => s.Name, StringComparer.OrdinalIgnoreCase)
                                .ToList();
        }, cancellationToken);

        public override Task<List<ManageFile>> GetFilesAsync(ManageContentType content, string key, CancellationToken cancellationToken) => Task.Run(() =>
        {
            var result = new List<ManageFile>();

            switch (content)
            {
                case ManageContentType.Beatmaps:
                {
                    string directory = System.IO.Path.Combine(songsPath.Value, key);

                    foreach (string file in safeGetFiles(directory, @"*", SearchOption.AllDirectories))
                        result.Add(ManageFile.FromPath(System.IO.Path.GetRelativePath(directory, file).Replace('\\', '/'), file));

                    break;
                }

                case ManageContentType.Skins:
                {
                    string directory = System.IO.Path.Combine(skinsDirectory, key);

                    if (Directory.Exists(directory))
                    {
                        foreach (string file in safeGetFiles(directory, @"*", SearchOption.AllDirectories))
                            result.Add(ManageFile.FromPath(System.IO.Path.GetRelativePath(directory, file).Replace('\\', '/'), file));
                    }
                    else
                    {
                        string archive = ManageFileSystem.ResolvePathUnder(skinsDirectory, key);

                        if (File.Exists(archive))
                        {
                            foreach ((string name, long size) in readArchiveEntries(archive))
                                result.Add(ManageFile.FromArchive(name, archive, size));
                        }
                    }

                    break;
                }

                case ManageContentType.Replays:
                {
                    string file = System.IO.Path.Combine(replaysDirectory, key);

                    if (File.Exists(file))
                        result.Add(ManageFile.FromPath(@"replay.osr", file));

                    break;
                }

                case ManageContentType.Rulesets:
                {
                    string file = System.IO.Path.Combine(Path, key + @".dll");

                    if (File.Exists(file))
                        result.Add(ManageFile.FromPath(key + @".dll", file));

                    break;
                }
            }

            return result;
        }, cancellationToken);

        public override Task DeleteAsync(ManageContentType content, IReadOnlyCollection<string> keys, CancellationToken cancellationToken) => Task.Run(() =>
        {
            switch (content)
            {
                case ManageContentType.Beatmaps:
                    foreach (string key in keys)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        ManageFileSystem.DeleteDirectoryUnder(songsDirectory, key);
                    }

                    break;

                case ManageContentType.Skins:
                    foreach (string key in keys)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        if (!ManageFileSystem.DeleteDirectoryUnder(skinsDirectory, key))
                        {
                            string archive = ManageFileSystem.ResolvePathUnder(skinsDirectory, key);

                            if (File.Exists(archive) && string.Equals(System.IO.Path.GetExtension(archive), @".osk", StringComparison.OrdinalIgnoreCase))
                                File.Delete(archive);
                        }
                    }

                    break;

                case ManageContentType.Replays:
                    foreach (string key in keys)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        string file = System.IO.Path.Combine(replaysDirectory, System.IO.Path.GetFileName(key));

                        if (File.Exists(file))
                            File.Delete(file);
                    }

                    break;

                case ManageContentType.Collections:
                    deleteCollections(new HashSet<string>(keys, StringComparer.Ordinal));
                    break;

                default:
                    throw new NotSupportedException($@"Deleting {content} is not supported for this installation.");
            }
        }, cancellationToken);

        public override Task SetSettingValueAsync(ManageSettingEntry entry, string value, CancellationToken cancellationToken) => Task.Run(() =>
        {
            string? path = settingsPath.Value;

            if (path == null)
                throw new InvalidOperationException(@"The installation does not contain a configuration file.");

            ManageIniFile.WriteValue(path, entry.Section, entry.Name, value);
            entry.Value = value;
            entry.Type = ManageSettingEntry.InferType(value);
        }, cancellationToken);

        public override void Dispose()
        {
        }

        private async Task ensureBeatmapLookupAsync(CancellationToken cancellationToken)
        {
            if (beatmapLookup != null)
                return;

            await LoadBeatmapSetsAsync(cancellationToken).ConfigureAwait(false);
        }

        public override bool SupportsWriting(ManageContentType content) => SupportsTransfer(content);

        public override bool SupportsDeleting(ManageContentType content) => content is ManageContentType.Beatmaps or ManageContentType.Skins or ManageContentType.Replays or ManageContentType.Collections;

        internal async Task<ManageStableDuplicates> BuildDuplicateIndexAsync(ManageContentType content, CancellationToken cancellationToken)
        {
            var index = new ManageStableDuplicates();

            if (content == ManageContentType.Beatmaps)
            {
                foreach (ManageBeatmapSetEntry set in await LoadBeatmapSetsAsync(cancellationToken).ConfigureAwait(false))
                    index.Add(set);
            }
            else if (content == ManageContentType.Skins)
            {
                await Task.Run(async () =>
                {
                    foreach (ManageSkinEntry skin in await LoadSkinsAsync(cancellationToken).ConfigureAwait(false))
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        List<ManageFile> files = await GetFilesAsync(content, skin.Key, cancellationToken).ConfigureAwait(false);
                        index.Add(skin.Name, ManageStableDuplicates.Fingerprint(files, cancellationToken));
                    }
                }, cancellationToken).ConfigureAwait(false);
            }

            return index;
        }

        public override Task<ManageWriteResult> WriteAsync(IReadOnlyList<ManageTransferItem> items, IProgress<float>? progress, CancellationToken cancellationToken) => Task.Run(async () =>
        {
            var result = new ManageWriteResult();
            if (items.Count == 0)
                return result;

            ManageStableDuplicates index = await BuildDuplicateIndexAsync(items[0].Content, cancellationToken).ConfigureAwait(false);

            for (int i = 0; i < items.Count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                ManageTransferItem item = items[i];

                try
                {
                    string? fingerprint = item.Skin == null ? null : ManageStableDuplicates.Fingerprint(item.Files, cancellationToken);
                    ManageStableDuplicates.Match match = item.BeatmapSet != null ? index.Compare(item.BeatmapSet)
                        : item.Skin != null ? index.Compare(item.Skin.Name, fingerprint) : ManageStableDuplicates.Match.New;

                    if (match == ManageStableDuplicates.Match.Conflict)
                        result.ConflictKeys.Add(item.Key);

                    bool written = match == ManageStableDuplicates.Match.New && (item.Content switch
                    {
                        ManageContentType.Beatmaps => writeDirectory(songsDirectory, item.Name, item.Files, cancellationToken),
                        ManageContentType.Skins => writeDirectory(skinsDirectory, item.Name, item.Files, cancellationToken),
                        ManageContentType.Replays => writeReplay(item),
                        ManageContentType.Collections => writeCollection(item),
                        ManageContentType.Rulesets => writeRuleset(item),
                        _ => throw new NotSupportedException(@"This content cannot be copied into an osu!stable installation."),
                    });

                    if (written)
                    {
                        result.WrittenKeys.Add(item.Key);

                        if (item.BeatmapSet != null)
                            index.Add(item.BeatmapSet);
                        if (item.Skin != null)
                            index.Add(item.Skin.Name, fingerprint);
                    }
                    else
                        result.SkippedKeys.Add(item.Key);
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception e)
                {
                    result.Failures.Add(new ManageWriteFailure(item.Name, e.Message));
                }

                progress?.Report((i + 1) / (float)items.Count);
            }

            return result;
        }, cancellationToken);

        /// <summary>
        /// Writes the files of an entry into a directory named after it.
        /// </summary>
        private static bool writeDirectory(string root, string name, IReadOnlyCollection<ManageFile> files, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(name) || files.Count == 0)
                return false;

            string directory = ManageFileSystem.ResolvePathUnder(root, name.GetValidFilename());

            if (Directory.Exists(directory) || File.Exists(directory))
                return false;

            string staging = ManageFileSystem.ResolvePathUnder(root, $@".manage-{Guid.NewGuid():N}");
            Directory.CreateDirectory(staging);

            try
            {
                foreach (ManageFile file in files)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    string destination = ManageFileSystem.ResolvePathUnder(staging, file.Filename);

                    if (File.Exists(destination))
                        throw new IOException(@"The entry contains duplicate file paths.");

                    using Stream source = file.Open();
                    ManageFileSystem.CopyFile(source, destination);
                }

                cancellationToken.ThrowIfCancellationRequested();
                Directory.Move(staging, directory);
                return true;
            }
            finally
            {
                if (Directory.Exists(staging))
                    Directory.Delete(staging, true);
            }
        }

        private bool writeReplay(ManageTransferItem item)
        {
            if (item.Files.Count == 0)
                return false;

            Directory.CreateDirectory(replaysDirectory);

            string name = item.Name.GetValidFilename();

            if (name.Length > 120)
                name = name.Substring(0, 120);

            string destination = System.IO.Path.Combine(replaysDirectory, $@"{name}.osr");

            for (int i = 2; File.Exists(destination); i++)
                destination = System.IO.Path.Combine(replaysDirectory, $@"{name} ({i}).osr");

            string staging = System.IO.Path.Combine(replaysDirectory, $@".manage-{Guid.NewGuid():N}.tmp");

            try
            {
                using (Stream source = item.Files[0].Open())
                    ManageFileSystem.CopyFile(source, staging);

                File.Move(staging, destination);
            }
            finally
            {
                File.Delete(staging);
            }

            return true;
        }

        private bool writeCollection(ManageTransferItem item)
        {
            if (item.Collection == null || string.IsNullOrWhiteSpace(item.Collection.Name))
                return false;

            List<StableCollection> collections = readCollections();
            StableCollection? existing = collections.FirstOrDefault(c => c.Name == item.Collection.Name);

            List<string> hashes = item.Collection.Beatmaps.Select(b => b.Hash).Where(h => !string.IsNullOrEmpty(h)).ToList();

            if (existing != null)
            {
                List<string> missing = hashes.Where(h => !existing.Hashes.Contains(h)).ToList();

                if (missing.Count == 0)
                    return false;

                existing.Hashes.AddRange(missing);
            }
            else
            {
                collections.Add(new StableCollection(item.Collection.Name, hashes));
            }

            writeCollections(collections);
            return true;
        }

        private bool writeRuleset(ManageTransferItem item)
        {
            if (item.Files.Count == 0)
                return false;

            bool written = false;

            foreach (ManageFile file in item.Files)
            {
                string destination = System.IO.Path.Combine(Path, System.IO.Path.GetFileName(file.Filename));

                if (File.Exists(destination))
                    continue;

                using (Stream source = file.Open())
                    ManageFileSystem.CopyFile(source, destination);

                written = true;
            }

            return written;
        }

        #region Directory resolution

        private string locateSongsPath()
        {
            string defaultPath = System.IO.Path.Combine(Path, @"Songs");

            try
            {
                foreach (string config in Directory.GetFiles(Path, @"osu!.*.cfg"))
                {
                    foreach (string line in File.ReadLines(config))
                    {
                        if (!line.StartsWith(@"BeatmapDirectory", StringComparison.OrdinalIgnoreCase))
                            continue;

                        string value = line.Split('=').LastOrDefault()?.Trim() ?? string.Empty;

                        return value.Length > 0 && System.IO.Path.IsPathFullyQualified(value) ? value : defaultPath;
                    }
                }
            }
            catch (Exception)
            {
                // An unreadable configuration just means the default location is used.
            }

            return defaultPath;
        }

        private string? locateSettingsPath()
        {
            try
            {
                string[] candidates = Directory.GetFiles(Path, @"osu!.*.cfg");

                // Prefer the file belonging to the current user when several exist.
                return candidates.FirstOrDefault(f => f.Contains(Environment.UserName, StringComparison.Ordinal))
                       ?? candidates.FirstOrDefault();
            }
            catch (Exception)
            {
                return null;
            }
        }

        private IEnumerable<string> enumerateBeatmapDirectories(string root)
        {
            if (!Directory.Exists(root))
                yield break;

            var pending = new Stack<string>();
            pending.Push(root);

            while (pending.Count > 0)
            {
                string directory = pending.Pop();
                string[] beatmaps;
                string[] children;

                try
                {
                    beatmaps = Directory.GetFiles(directory, @"*.osu");
                    children = Directory.GetDirectories(directory);
                }
                catch (Exception)
                {
                    // Directories which cannot be enumerated are skipped rather than failing the whole scan.
                    continue;
                }

                if (beatmaps.Length > 0)
                {
                    // A directory holding beatmaps is a set; nested directories belong to it rather than to other sets.
                    if (directory != root)
                        yield return directory;

                    continue;
                }

                foreach (string child in children)
                    pending.Push(child);
            }
        }

        private (int sets, int difficulties) countBeatmaps(CancellationToken cancellationToken)
        {
            int sets = 0;
            int difficulties = 0;

            foreach (string directory in enumerateBeatmapDirectories(songsPath.Value))
            {
                cancellationToken.ThrowIfCancellationRequested();

                sets++;
                difficulties += safeGetFiles(directory, @"*.osu").Length;
            }

            return (sets, difficulties);
        }

        private List<StableSkin> enumerateSkins()
        {
            var result = new List<StableSkin>();

            try
            {
                if (!Directory.Exists(skinsDirectory))
                    return result;

                foreach (string directory in Directory.GetDirectories(skinsDirectory))
                {
                    string ini = System.IO.Path.Combine(directory, @"skin.ini");
                    (string name, string author) = readSkinIni(ini, System.IO.Path.GetFileName(directory));

                    result.Add(new StableSkin(System.IO.Path.GetFileName(directory), name, author));
                }

                foreach (string archive in Directory.GetFiles(skinsDirectory, @"*.osk"))
                {
                    string name = System.IO.Path.GetFileNameWithoutExtension(archive);
                    (string parsedName, string author) = readSkinIniFromArchive(archive);

                    result.Add(new StableSkin(System.IO.Path.GetFileName(archive), parsedName.Length > 0 ? parsedName : name, author));
                }
            }
            catch (Exception)
            {
                // An unreadable skins directory yields whatever was enumerated so far.
            }

            return result;
        }

        private List<string> enumerateReplayFiles()
        {
            return safeGetFiles(replaysDirectory, @"*.osr").ToList();
        }

        private List<string> enumerateRulesets()
        {
            return safeGetFiles(Path, @"osu.Game.Rulesets.*.dll").ToList();
        }

        #endregion

        #region Stable data parsing

        private List<StableCollection> readCollections()
        {
            var result = new List<StableCollection>();

            if (!File.Exists(collectionsFile))
                return result;

            try
            {
                using (var stream = File.OpenRead(collectionsFile))
                using (var reader = new SerializationReader(stream))
                {
                    reader.ReadInt32(); // version

                    int count = reader.ReadInt32();

                    for (int i = 0; i < count; i++)
                    {
                        string name = reader.ReadString();
                        int beatmapCount = reader.ReadInt32();

                        var hashes = new List<string>(beatmapCount);

                        for (int j = 0; j < beatmapCount; j++)
                        {
                            hashes.Add(reader.ReadString());
                        }

                        result.Add(new StableCollection(name, hashes));
                    }
                }
            }
            catch (Exception)
            {
                // A malformed or missing collection database is treated as empty.
            }

            return result;
        }

        public override Task RemoveFromCollectionAsync(ManageCollectionEntry collection, string hash, CancellationToken cancellationToken) => Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            List<StableCollection> collections = readCollections();
            bool changed = false;

            foreach (StableCollection stored in collections)
            {
                if (!string.Equals(stored.Name, collection.Name, StringComparison.Ordinal))
                    continue;

                if (!stored.Hashes.Remove(hash))
                    continue;

                changed = true;
            }

            if (changed)
                writeCollections(collections);
        }, cancellationToken);

        private void deleteCollections(HashSet<string> names)
        {
            writeCollections(readCollections().Where(c => !names.Contains(c.Name)).ToList());
        }

        private void writeCollections(List<StableCollection> collections)
        {
            if (collections.Count == 0)
            {
                if (File.Exists(collectionsFile))
                    File.Delete(collectionsFile);

                return;
            }

            using (var stream = File.Create(collectionsFile))
            using (var writer = new SerializationWriter(stream))
            {
                writer.Write(20260101);
                writer.Write(collections.Count);

                foreach (StableCollection collection in collections)
                {
                    writer.Write(collection.Name);
                    writer.Write(collection.Hashes.Count);

                    foreach (string hash in collection.Hashes)
                        writer.Write(hash);
                }
            }
        }

        private static (string name, string author) readSkinIni(string path, string fallbackName)
        {
            string name = string.Empty;
            string author = string.Empty;

            if (!File.Exists(path))
                return (fallbackName, author);

            try
            {
                foreach (string rawLine in File.ReadLines(path))
                {
                    string line = rawLine.Trim();

                    int separator = line.IndexOf(':');

                    if (separator <= 0)
                        continue;

                    string key = line.Substring(0, separator).Trim();
                    string value = line.Substring(separator + 1).Trim();

                    if (string.Equals(key, @"Name", StringComparison.OrdinalIgnoreCase))
                        name = value;
                    else if (string.Equals(key, @"Author", StringComparison.OrdinalIgnoreCase))
                        author = value;
                }
            }
            catch (Exception)
            {
                // Fall back to the directory name.
            }

            return (name.Length > 0 ? name : fallbackName, author);
        }

        private static (string name, string author) readSkinIniFromArchive(string archive)
        {
            try
            {
                using (ZipArchive zip = ZipFile.OpenRead(archive))
                {
                    ZipArchiveEntry? entry = zip.Entries.FirstOrDefault(e => string.Equals(e.FullName, @"skin.ini", StringComparison.OrdinalIgnoreCase));

                    if (entry == null)
                        return (string.Empty, string.Empty);

                    using (var reader = new StreamReader(entry.Open(), Encoding.UTF8, true))
                    {
                        string name = string.Empty;
                        string author = string.Empty;

                        while (reader.ReadLine() is { } rawLine)
                        {
                            string line = rawLine.Trim();

                            int separator = line.IndexOf(':');

                            if (separator <= 0)
                                continue;

                            string key = line.Substring(0, separator).Trim();
                            string value = line.Substring(separator + 1).Trim();

                            if (string.Equals(key, @"Name", StringComparison.OrdinalIgnoreCase))
                                name = value;
                            else if (string.Equals(key, @"Author", StringComparison.OrdinalIgnoreCase))
                                author = value;
                        }

                        return (name, author);
                    }
                }
            }
            catch (Exception)
            {
                return (string.Empty, string.Empty);
            }
        }

        private static IEnumerable<(string name, long size)> readArchiveEntries(string archive)
        {
            var result = new List<(string, long)>();

            try
            {
                using (ZipArchive zip = ZipFile.OpenRead(archive))
                {
                    foreach (ZipArchiveEntry entry in zip.Entries)
                    {
                        if (entry.FullName.EndsWith('/'))
                            continue;

                        result.Add((entry.FullName, entry.Length));
                    }
                }
            }
            catch (Exception)
            {
                // An unreadable archive contributes no files.
            }

            return result;
        }

        private static string computeMd5(string path)
        {
            try
            {
                using Stream stream = File.OpenRead(path);
                return Convert.ToHexStringLower(MD5.HashData(stream));
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }

        /// <summary>
        /// The identifier osu!stable prefixes the folder of a beatmap set with, or an empty string when it has none.
        /// </summary>
        /// <remarks>
        /// Sets which were never submitted are stored in a folder named after their artist and title only, so there is no
        /// identifier to show for them.
        /// </remarks>
        private static string folderId(string folder)
        {
            int end = 0;

            while (end < folder.Length && char.IsAsciiDigit(folder[end]))
                end++;

            if (end == 0)
                return string.Empty;

            // the identifier is followed by a space in osu!stable's folder naming.
            return end == folder.Length || folder[end] == ' ' ? folder.Substring(0, end) : string.Empty;
        }

        private static string? rulesetShortNameFromAssembly(string assemblyName)
        {
            const string prefix = @"osu.Game.Rulesets.";

            if (!assemblyName.StartsWith(prefix, StringComparison.Ordinal))
                return null;

            return assemblyName.Substring(prefix.Length).ToLowerInvariant() switch
            {
                @"osu" => @"osu",
                @"taiko" => @"taiko",
                @"catch" => @"fruits",
                @"mania" => @"mania",
                var other => other,
            };
        }

        private static int rulesetOnlineId(string shortName)
        {
            switch (shortName)
            {
                case @"osu": return 0;
                case @"taiko": return 1;
                case @"fruits": return 2;
                case @"mania": return 3;
                default: return -1;
            }
        }

        private static string getFileVersion(string path)
        {
            try
            {
                return FileVersionInfo.GetVersionInfo(path).FileVersion ?? string.Empty;
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }

        private static DateTimeOffset safeLastWriteTime(string path)
        {
            try
            {
                return new DateTimeOffset(File.GetLastWriteTimeUtc(path), TimeSpan.Zero);
            }
            catch (Exception)
            {
                return DateTimeOffset.MinValue;
            }
        }

        #endregion

        #region Filesystem helpers

        private static string[] safeGetFiles(string directory, string pattern, SearchOption option = SearchOption.TopDirectoryOnly)
        {
            try
            {
                return Directory.Exists(directory) ? Directory.GetFiles(directory, pattern, option) : Array.Empty<string>();
            }
            catch (Exception)
            {
                return Array.Empty<string>();
            }
        }

        #endregion

        private readonly record struct StableSkin(string Key, string Name, string Author);

        private sealed record StableCollection(string Name, List<string> Hashes);

        /// <summary>
        /// The fields of an <c>.osu</c> file which are needed to describe it in a list.
        /// </summary>
        private readonly record struct StableBeatmapHeader(string Title, string Artist, string Creator, string DifficultyName, int BeatmapSetID, int BeatmapID, string RulesetShortName)
        {
            public static StableBeatmapHeader Read(string path)
            {
                string title = string.Empty;
                string artist = string.Empty;
                string creator = string.Empty;
                string difficultyName = System.IO.Path.GetFileNameWithoutExtension(path);
                int beatmapSetId = -1;
                int beatmapId = -1;
                string ruleset = @"osu";

                try
                {
                    using (var reader = new StreamReader(File.OpenRead(path), Encoding.UTF8, true))
                    {
                        while (reader.ReadLine() is { } rawLine)
                        {
                            string line = rawLine.Trim();

                            if (line.Length == 0)
                            {
                                if (title.Length > 0)
                                    break;

                                continue;
                            }

                            if (line[0] == '[' && line[^1] == ']')
                            {
                                // Everything of interest lives in the metadata and general sections.
                                if (line is @"[HitObjects]" or @"[Events]" or @"[TimingPoints]" or @"[Colours]")
                                    break;

                                continue;
                            }

                            int separator = line.IndexOf(':');

                            if (separator <= 0)
                                continue;

                            string key = line.Substring(0, separator).Trim();
                            string value = line.Substring(separator + 1).Trim();

                            switch (key)
                            {
                                case @"Title":
                                    title = value;
                                    break;

                                case @"Artist":
                                    artist = value;
                                    break;

                                case @"Creator":
                                    creator = value;
                                    break;

                                case @"Version":
                                    difficultyName = value;
                                    break;

                                case @"BeatmapSetID":
                                    int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out beatmapSetId);
                                    break;

                                case @"BeatmapID":
                                    int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out beatmapId);
                                    break;

                                case @"Mode":
                                    ruleset = int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int mode) ? modeToShortName(mode) : @"osu";
                                    break;
                            }
                        }
                    }
                }
                catch (Exception)
                {
                    // A file which cannot be read is still listed, using whatever was parsed before the failure.
                }

                return new StableBeatmapHeader(title, artist, creator, difficultyName, beatmapSetId, beatmapId, ruleset);
            }

            private static string modeToShortName(int mode)
            {
                switch (mode)
                {
                    case 1: return @"taiko";
                    case 2: return @"fruits";
                    case 3: return @"mania";
                    default: return @"osu";
                }
            }
        }

        /// <summary>
        /// The fields of an <c>.osr</c> file which are needed to describe it in a list.
        /// </summary>
        private readonly record struct StableReplayHeader(string BeatmapHash, string Player, string RulesetShortName)
        {
            public static StableReplayHeader Read(string path)
            {
                try
                {
                    using (var stream = File.OpenRead(path))
                    using (var reader = new SerializationReader(stream))
                    {
                        byte mode = reader.ReadByte();
                        reader.ReadInt32(); // version
                        string beatmapHash = reader.ReadString();
                        string player = reader.ReadString();

                        string ruleset = mode switch
                        {
                            1 => @"taiko",
                            2 => @"fruits",
                            3 => @"mania",
                            _ => @"osu",
                        };

                        return new StableReplayHeader(beatmapHash, player, ruleset);
                    }
                }
                catch (Exception)
                {
                    return new StableReplayHeader(string.Empty, string.Empty, @"osu");
                }
            }
        }
    }
}
