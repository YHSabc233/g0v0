// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using osu.Framework.Logging;
using osu.Game.Beatmaps;
using osu.Game.Beatmaps.Formats;
using osu.Game.Collections;
using osu.Game.Database;
using osu.Game.IO;
using osu.Game.Extensions;
using osu.Game.Models;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Configuration;
using osu.Game.Rulesets.Objects.Types;
using osu.Game.Scoring;
using osu.Game.Skinning;
using Realms;

namespace osu.Game.Screens.Manage
{
    /// <summary>
    /// An installation of g0v0!/lazer, read from and written to through its realm database.
    /// </summary>
    public class LazerManageInstance : ManageInstance
    {
        private const string ruleset_config_filename = @"rulesets.json";

        private readonly LazerStorage storage;

        /// <summary>
        /// The realm access of the running client, when this is its own installation.
        /// </summary>
        private readonly RealmAccess? runningRealm;

        public LazerManageInstance(string path)
            : this(path, null)
        {
        }

        /// <param name="path">The root directory of the installation.</param>
        /// <param name="runningRealm">
        /// The realm access of the running client, when the installation is the one it is running from. Its database is
        /// already open in this process, so it can only be reached through that access rather than through a second
        /// connection, which realm rejects.
        /// </param>
        public LazerManageInstance(string path, RealmAccess? runningRealm)
            : base(ManageInstanceKind.Lazer, path)
        {
            this.runningRealm = runningRealm;
            storage = new LazerStorage(path);
        }

        public override bool IsRunning => runningRealm != null;

        public override bool SupportsDifficultyVisibility => true;

        public override bool SupportsRulesetToggle => true;

        private string rulesetConfigPath => System.IO.Path.Combine(Path, @"rulesets", ruleset_config_filename);

        private string settingsPath => System.IO.Path.Combine(Path, @"game.ini");

        /// <summary>
        /// Whether the directory looks like the data directory of a g0v0!/lazer installation.
        /// </summary>
        public static bool IsUsableRoot(string path)
            => File.Exists(System.IO.Path.Combine(path, OsuGameBase.CLIENT_DATABASE_FILENAME));

        /// <summary>
        /// Reads from the installation's database.
        /// </summary>
        private void read(Action<Realm> action)
        {
            if (runningRealm != null)
            {
                runningRealm.Run(action);
                return;
            }

            using (Realm realm = storage.OpenRealm())
                action(realm);
        }

        /// <summary>
        /// Writes to the installation's database, as a single transaction.
        /// </summary>
        private void mutate(Action<Realm> action)
        {
            if (runningRealm != null)
            {
                // the access of the running client owns the transaction, so the action must not open its own.
                runningRealm.Write(action);
                return;
            }

            using (Realm realm = storage.OpenRealm(writable: true))
                realm.Write(() => action(realm));
        }

        /// <summary>
        /// The schema version shown by the statistics tab.
        /// </summary>
        private string? databaseVersion => runningRealm != null
            ? RealmAccess.SCHEMA_VERSION.ToString(CultureInfo.InvariantCulture)
            : storage.SourceSchemaVersion?.ToString(CultureInfo.InvariantCulture);

        public override Task<ManageStatistics> LoadStatisticsAsync(IProgress<ManageStatistics>? progress, CancellationToken cancellationToken) => Task.Run(() =>
        {
            var statistics = new ManageStatistics
            {
                ClientVersion = RunningClientVersion ?? (IsRunning ? ManageInstallVersion.GetRunningVersion() : ManageInstallVersion.GetClientVersion(Path)),
            };

            try
            {
                read(realm =>
                {
                    statistics.DatabaseVersion = databaseVersion;
                    progress?.Report(statistics);

                    statistics.Rulesets = realm.All<RulesetInfo>().Count();
                    progress?.Report(statistics);

                    statistics.Collections = realm.All<BeatmapCollection>().Count();
                    progress?.Report(statistics);

                    cancellationToken.ThrowIfCancellationRequested();

                    statistics.BeatmapSets = realm.All<BeatmapSetInfo>().Where(s => !s.DeletePending).Count();
                    progress?.Report(statistics);

                    cancellationToken.ThrowIfCancellationRequested();

                    statistics.Difficulties = realm.All<BeatmapInfo>().Filter(@"BeatmapSet != nil AND BeatmapSet.DeletePending == false").Count();
                    progress?.Report(statistics);

                    cancellationToken.ThrowIfCancellationRequested();

                    statistics.Skins = realm.All<SkinInfo>().Where(s => !s.DeletePending).Count();
                    progress?.Report(statistics);

                    cancellationToken.ThrowIfCancellationRequested();

                    statistics.Replays = realm.All<ScoreInfo>().Filter(@"DeletePending == false AND Files.@count > 0").Count();
                    progress?.Report(statistics);
                });
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception e)
            {
                Logger.Error(e, $@"Could not read statistics from {Path}.", LoggingTarget.Database);
            }

            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                statistics.StorageBytes = ManageFileSystem.DirectorySize(storage.FileStorePath, cancellationToken, allowPartial: false)
                                          + new System.IO.FileInfo(storage.DatabasePath).Length;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                Logger.Error(e, $@"Could not measure storage used by {Path}.", LoggingTarget.Database);
            }

            statistics.IsComplete = true;
            return statistics;
        }, cancellationToken);

        public override Task<List<ManageBeatmapSetEntry>> LoadBeatmapSetsAsync(CancellationToken cancellationToken) => Task.Run(() =>
        {
            var result = new List<ManageBeatmapSetEntry>();

            read(realm =>
            {
                foreach (BeatmapSetInfo set in realm.All<BeatmapSetInfo>())
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    if (set.DeletePending)
                        continue;

                    var difficulties = new List<ManageDifficultyEntry>();

                    foreach (BeatmapInfo beatmap in set.Beatmaps.OrderBy(b => b.DifficultyName, StringComparer.OrdinalIgnoreCase))
                    {
                        string mapper = beatmap.Metadata?.Author?.Username ?? string.Empty;

                        difficulties.Add(new ManageDifficultyEntry
                        {
                            Key = beatmap.ID.ToString(),
                            OnlineID = beatmap.OnlineID,
                            DifficultyName = beatmap.DifficultyName,
                            MD5Hash = beatmap.MD5Hash,
                            RulesetShortName = beatmap.Ruleset?.ShortName ?? string.Empty,
                            Mapper = mapper,
                            Hidden = beatmap.Hidden,
                            SearchText = ManageEntry.JoinSearchText(beatmap.DifficultyName, mapper, beatmap.Ruleset?.ShortName),
                        });
                    }

                    IBeatmapMetadataInfo metadata = set.Metadata;

                    result.Add(new ManageBeatmapSetEntry
                    {
                        Key = set.ID.ToString(),
                        DisplayID = set.OnlineID > 0 ? set.OnlineID.ToString(CultureInfo.InvariantCulture) : string.Empty,
                        OnlineID = set.OnlineID,
                        Title = metadata.Title,
                        Artist = metadata.Artist,
                        Difficulties = difficulties,
                        SearchText = ManageEntry.JoinSearchText(
                            metadata.Title,
                            metadata.Artist,
                            set.OnlineID > 0 ? set.OnlineID.ToString(CultureInfo.InvariantCulture) : null,
                            string.Join(' ', difficulties.Select(d => d.SearchText))),
                    });
                }
            });

            result.Sort((a, b) => string.Compare(a.Title, b.Title, StringComparison.OrdinalIgnoreCase));
            return result;
        }, cancellationToken);

        public override Task<List<ManageSkinEntry>> LoadSkinsAsync(CancellationToken cancellationToken) => Task.Run(() =>
        {
            var result = new List<ManageSkinEntry>();

            read(realm =>
            {
                foreach (SkinInfo skin in realm.All<SkinInfo>())
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    if (skin.DeletePending)
                        continue;

                    string name = string.IsNullOrWhiteSpace(skin.Name) ? shortId(skin.ID) : skin.Name;

                    result.Add(new ManageSkinEntry
                    {
                        Key = skin.ID.ToString(),
                        Name = name,
                        Creator = skin.Creator ?? string.Empty,
                        BuiltIn = skin.Protected,
                        SearchText = ManageEntry.JoinSearchText(name, skin.Creator),
                    });
                }
            });

            result.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
            return result;
        }, cancellationToken);

        public override Task<List<ManageCollectionEntry>> LoadCollectionsAsync(CancellationToken cancellationToken) => Task.Run(() =>
        {
            var result = new List<ManageCollectionEntry>();

            read(realm =>
            {
                Dictionary<string, string> beatmapsByHash = buildBeatmapLookup(realm, cancellationToken);

                foreach (BeatmapCollection collection in realm.All<BeatmapCollection>())
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    var beatmaps = new List<ManageCollectionBeatmapEntry>();

                    foreach (string hash in collection.BeatmapMD5Hashes)
                    {
                        beatmaps.Add(new ManageCollectionBeatmapEntry
                        {
                            Hash = hash,
                            Description = beatmapsByHash.TryGetValue(hash, out string? description) ? description : hash,
                        });
                    }

                    result.Add(new ManageCollectionEntry
                    {
                        Key = collection.ID.ToString(),
                        Name = collection.Name,
                        Beatmaps = beatmaps,
                        BeatmapCount = collection.BeatmapMD5Hashes.Count,
                        SearchText = ManageEntry.JoinSearchText(collection.Name, string.Join(' ', beatmaps.Select(b => b.Description))),
                    });
                }
            });

            result.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
            return result;
        }, cancellationToken);

        public override Task<List<ManageScoreEntry>> LoadScoresAsync(CancellationToken cancellationToken) => Task.Run(() =>
        {
            var result = new List<ManageScoreEntry>();

            read(realm =>
            {
                foreach (ScoreInfo score in realm.All<ScoreInfo>())
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    if (score.DeletePending || score.Files.Count == 0)
                        continue;

                    BeatmapInfo? beatmap = score.BeatmapInfo;

                    string beatmapName = beatmap?.Metadata?.Title ?? score.BeatmapHash;
                    string difficulty = beatmap?.DifficultyName ?? string.Empty;
                    string player = score.RealmUser?.Username ?? string.Empty;

                    result.Add(new ManageScoreEntry
                    {
                        Key = score.ID.ToString(),
                        BeatmapName = beatmapName,
                        DifficultyName = difficulty,
                        Player = player,
                        RulesetShortName = score.Ruleset?.ShortName ?? string.Empty,
                        Date = score.Date,
                        SearchText = ManageEntry.JoinSearchText(beatmapName, difficulty, player),
                    });
                }
            });

            result.Sort((a, b) => b.Date.CompareTo(a.Date));
            return result;
        }, cancellationToken);

        public override Task<List<ManageRulesetEntry>> LoadRulesetsAsync(CancellationToken cancellationToken) => Task.Run(() =>
        {
            var result = new List<ManageRulesetEntry>();
            HashSet<string> disabled = readDisabledRulesets();

            read(realm =>
            {
                foreach (RulesetInfo info in realm.All<RulesetInfo>())
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    result.Add(new ManageRulesetEntry
                    {
                        Key = info.ShortName,
                        ShortName = info.ShortName,
                        Name = info.Name,
                        Version = getRulesetVersion(info),
                        OnlineID = info.OnlineID,
                        Enabled = !disabled.Contains(info.ShortName),
                        // the rulesets which ship with the client are always loaded, and cannot be disabled.
                        CanToggle = !info.IsBuiltinRuleset(),
                        SearchText = ManageEntry.JoinSearchText(info.ShortName, info.Name, info.InstantiationInfo),
                    });
                }
            });

            result.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
            return result;
        }, cancellationToken);

        public override Task<List<ManageSettingEntry>> LoadSettingsAsync(CancellationToken cancellationToken) => Task.Run(() =>
        {
            string path = settingsPath;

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

            if (!Guid.TryParse(key, out Guid id))
                return result;

            read(realm =>
            {
                switch (content)
                {
                    case ManageContentType.Beatmaps:
                        addNamedFiles(result, realm.Find<BeatmapSetInfo>(id)?.Files);
                        break;

                    case ManageContentType.Skins:
                        addNamedFiles(result, realm.Find<SkinInfo>(id)?.Files);
                        break;

                    case ManageContentType.Replays:
                        addNamedFiles(result, realm.Find<ScoreInfo>(id)?.Files);
                        break;
                }
            });

            return result;
        }, cancellationToken);

        public override Task SetDifficultyHiddenAsync(ManageBeatmapSetEntry set, ManageDifficultyEntry difficulty, bool hidden, CancellationToken cancellationToken) => Task.Run(() =>
        {
            if (!Guid.TryParse(difficulty.Key, out Guid id))
                return;

            mutate(realm =>
            {
                BeatmapInfo? beatmap = realm.Find<BeatmapInfo>(id);

                if (beatmap == null || beatmap.Hidden == hidden)
                    return;

                beatmap.Hidden = hidden;
            });
        }, cancellationToken);

        public override Task DeleteAsync(ManageContentType content, IReadOnlyCollection<string> keys, CancellationToken cancellationToken) => Task.Run(() =>
        {
            IEnumerable<Guid> ids = parseKeys(keys).ToList();

            mutate(realm =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                switch (content)
                {
                    case ManageContentType.Beatmaps:
                        foreach (Guid id in ids)
                        {
                            BeatmapSetInfo? set = realm.Find<BeatmapSetInfo>(id);

                            if (set != null)
                                set.DeletePending = true;
                        }

                        break;

                    case ManageContentType.Skins:
                        foreach (Guid id in ids)
                        {
                            SkinInfo? skin = realm.Find<SkinInfo>(id);

                            if (skin is { Protected: false })
                                skin.DeletePending = true;
                        }

                        break;

                    case ManageContentType.Replays:
                        foreach (Guid id in ids)
                        {
                            ScoreInfo? score = realm.Find<ScoreInfo>(id);

                            if (score != null)
                                score.DeletePending = true;
                        }

                        break;

                    case ManageContentType.Collections:
                        foreach (Guid id in ids)
                        {
                            BeatmapCollection? collection = realm.Find<BeatmapCollection>(id);

                            if (collection != null)
                                realm.Remove(collection);
                        }

                        break;

                    default:
                        throw new NotSupportedException($@"Deleting {content} is not supported for this installation.");
                }
            });
        }, cancellationToken);

        public override Task SetRulesetEnabledAsync(string shortName, bool enabled, CancellationToken cancellationToken) => Task.Run(() =>
        {
            string name = string.Empty;
            string instantiationInfo = string.Empty;
            int onlineId = 0;
            bool exists = false;

            read(realm =>
            {
                RulesetInfo? info = realm.All<RulesetInfo>().FirstOrDefault(r => r.ShortName == shortName);

                // a ruleset which ships with the client is always loaded, and the client would ignore the change anyway.
                if (info == null || info.IsBuiltinRuleset())
                    return;

                exists = true;
                name = info.Name;
                instantiationInfo = info.InstantiationInfo;
                onlineId = info.OnlineID;
            });

            if (!exists)
                return;

            JObject config = readRulesetConfig();

            var disabled = config[nameof(RulesetManagementConfig.DisabledRulesets)] as JArray ?? new JArray();
            var known = config[nameof(RulesetManagementConfig.KnownRulesets)] as JArray ?? new JArray();

            disabled = new JArray(disabled.Where(i => !string.Equals(i.Value<string>(nameof(RulesetInfo.ShortName)), shortName, StringComparison.Ordinal)));
            known = new JArray(known.Where(i => !string.Equals(i.Value<string>(nameof(RulesetInfo.ShortName)), shortName, StringComparison.Ordinal)));

            if (!enabled)
                disabled.Add(new JObject
                {
                    [nameof(RulesetInfo.ShortName)] = shortName,
                    [nameof(RulesetInfo.Name)] = name,
                    [nameof(RulesetInfo.InstantiationInfo)] = instantiationInfo,
                    [nameof(RulesetInfo.OnlineID)] = onlineId,
                });
            else
                known.Add(new JObject
                {
                    [nameof(RulesetInfo.ShortName)] = shortName,
                    [nameof(RulesetInfo.Name)] = name,
                    [nameof(RulesetInfo.InstantiationInfo)] = instantiationInfo,
                    [nameof(RulesetInfo.OnlineID)] = onlineId,
                });

            config[nameof(RulesetManagementConfig.DisabledRulesets)] = disabled;
            config[nameof(RulesetManagementConfig.KnownRulesets)] = known;

            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(rulesetConfigPath)!);
            File.WriteAllText(rulesetConfigPath, config.ToString(Formatting.Indented));
        }, cancellationToken);

        public override Task SetSettingValueAsync(ManageSettingEntry entry, string value, CancellationToken cancellationToken) => Task.Run(() =>
        {
            ManageIniFile.WriteValue(settingsPath, entry.Section, entry.Name, value);
        }, cancellationToken);

        public override Task RemoveFromCollectionAsync(ManageCollectionEntry collection, string hash, CancellationToken cancellationToken) => Task.Run(() =>
        {
            if (!Guid.TryParse(collection.Key, out Guid id))
                return;

            mutate(realm =>
            {
                BeatmapCollection? target = realm.Find<BeatmapCollection>(id);

                if (target == null || !target.BeatmapMD5Hashes.Contains(hash))
                    return;

                target.BeatmapMD5Hashes.Remove(hash);
            });
        }, cancellationToken);

        public override void Dispose() => storage.Dispose();

        public override bool SupportsWriting(ManageContentType content)
            => content == ManageContentType.Rulesets ||
               (IsRunning || storage.SourceSchemaVersion == RealmAccess.SCHEMA_VERSION) && content is (ManageContentType.Beatmaps or ManageContentType.Skins or ManageContentType.Collections);

        public override bool SupportsDeleting(ManageContentType content)
            => (IsRunning || storage.SourceSchemaVersion == RealmAccess.SCHEMA_VERSION)
               && content is ManageContentType.Beatmaps or ManageContentType.Skins or ManageContentType.Replays or ManageContentType.Collections;

        public override Task<ManageWriteResult> WriteAsync(IReadOnlyList<ManageTransferItem> items, IProgress<float>? progress, CancellationToken cancellationToken) => Task.Run(() =>
        {
            var result = new ManageWriteResult();

            for (int i = 0; i < items.Count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                ManageTransferItem item = items[i];

                try
                {
                    // a ruleset is a file next to the database, so it must not keep a database transaction open.
                    bool written = item.Content == ManageContentType.Rulesets
                        ? writeRuleset(item)
                        : writeToDatabase(item, cancellationToken);

                    if (written)
                        result.WrittenKeys.Add(item.Key);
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
        /// Writes a single entry into the installation's database, as its own transaction.
        /// </summary>
        private bool writeToDatabase(ManageTransferItem item, CancellationToken cancellationToken)
        {
            bool written = false;

            mutate(realm =>
            {
                written = item.Content switch
                {
                    ManageContentType.Beatmaps => writeBeatmapSet(realm, item, cancellationToken),
                    ManageContentType.Skins => writeSkin(realm, item, cancellationToken),
                    ManageContentType.Collections => writeCollection(realm, item),
                    _ => throw new NotSupportedException(@"This content cannot be copied into a lazer installation."),
                };
            });

            return written;
        }

        /// <summary>
        /// Rebuilds a beatmap set from the <c>.osu</c> files of an entry, in the same way an archive import would.
        /// </summary>
        private bool writeBeatmapSet(Realm realm, ManageTransferItem item, CancellationToken cancellationToken)
        {
            var beatmaps = new List<BeatmapInfo>();
            var osuFiles = new List<(string filename, byte[] content)>();

            foreach (ManageFile file in item.Files)
            {
                cancellationToken.ThrowIfCancellationRequested();

                // Only files at the root of the set are picked up as difficulties, matching the archive importer.
                if (file.Filename.Contains('/') || !file.Filename.EndsWith(@".osu", StringComparison.OrdinalIgnoreCase))
                    continue;

                byte[] content = readAllBytes(file);

                if (content.Length == 0)
                    continue;

                string md5 = Convert.ToHexStringLower(MD5.HashData(content));

                if (realm.All<BeatmapInfo>().Filter(@"MD5Hash == $0", md5).FirstOrDefault() != null)
                    continue;

                BeatmapInfo? beatmap = createBeatmap(realm, content);

                if (beatmap == null)
                    continue;

                beatmaps.Add(beatmap);
                osuFiles.Add((file.Filename, content));
            }

            if (beatmaps.Count == 0)
                return false;

            List<RealmNamedFileUsage> usages = importFiles(realm, item.Files, cancellationToken);

            var set = new BeatmapSetInfo
            {
                ID = Guid.NewGuid(),
                OnlineID = item.BeatmapSet?.OnlineID ?? -1,
                DateAdded = DateTimeOffset.UtcNow,
                Hash = computeSetHash(osuFiles),
            };

            set.Files.AddRange(usages);

            foreach (BeatmapInfo beatmap in beatmaps)
            {
                set.Beatmaps.Add(beatmap);
                beatmap.BeatmapSet = set;
            }

            foreach (RealmNamedFileUsage usage in usages)
                realm.Add(usage.File, true);

            realm.Add(set);

            return true;
        }

        private bool writeSkin(Realm realm, ManageTransferItem item, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(item.Name))
                return false;

            if (realm.All<SkinInfo>().Filter(@"Name == $0", item.Name).FirstOrDefault() != null)
                return false;

            List<RealmNamedFileUsage> usages = importFiles(realm, item.Files, cancellationToken);

            if (usages.Count == 0)
                throw new InvalidOperationException(@"The skin does not contain any files.");

            var skin = new SkinInfo
            {
                ID = Guid.NewGuid(),
                Name = item.Name,
                Creator = item.Skin?.Creator ?? string.Empty,
                InstantiationInfo = typeof(LegacySkin).GetInvariantInstantiationInfo(),
                Hash = computeSkinHash(item.Files),
                Protected = false,
            };

            skin.Files.AddRange(usages);

            foreach (RealmNamedFileUsage usage in usages)
                realm.Add(usage.File, true);

            realm.Add(skin);

            return true;
        }

        private bool writeCollection(Realm realm, ManageTransferItem item)
        {
            if (item.Collection == null || string.IsNullOrWhiteSpace(item.Name))
                return false;

            List<string> hashes = item.Collection.Beatmaps.Select(b => b.Hash).Where(h => !string.IsNullOrEmpty(h)).ToList();

            BeatmapCollection? existing = realm.All<BeatmapCollection>().FirstOrDefault(c => c.Name == item.Name);

            if (existing != null)
            {
                List<string> missing = hashes.Where(h => !existing.BeatmapMD5Hashes.Contains(h)).ToList();

                if (missing.Count == 0)
                    return false;

                foreach (string hash in missing)
                    existing.BeatmapMD5Hashes.Add(hash);

                existing.LastModified = DateTimeOffset.UtcNow;

                return true;
            }

            realm.Add(new BeatmapCollection(item.Name, hashes));

            return true;
        }

        /// <summary>
        /// Copies the assembly of a ruleset into the destination's rulesets directory.
        /// </summary>
        /// <remarks>
        /// The installation only becomes aware of the ruleset once it next starts, as its ruleset store is built at
        /// startup.
        /// </remarks>
        private bool writeRuleset(ManageTransferItem item)
        {
            if (item.Files.Count == 0)
                return false;

            string directory = System.IO.Path.Combine(Path, @"rulesets");

            Directory.CreateDirectory(directory);

            bool written = false;

            foreach (ManageFile file in item.Files)
            {
                string destination = System.IO.Path.Combine(directory, System.IO.Path.GetFileName(file.Filename));

                if (File.Exists(destination))
                    continue;

                using (Stream source = file.Open())
                    ManageFileSystem.CopyFile(source, destination);

                written = true;
            }

            return written;
        }

        /// <summary>
        /// Copies the files of an entry into the file store, returning the usages to link them with a model.
        /// </summary>
        private List<RealmNamedFileUsage> importFiles(Realm realm, IEnumerable<ManageFile> files, CancellationToken cancellationToken)
        {
            var usages = new List<RealmNamedFileUsage>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (ManageFile file in files)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (string.IsNullOrEmpty(file.Filename) || !seen.Add(file.Filename))
                    continue;

                string hash = storeFile(file);
                RealmFile realmFile = realm.Find<RealmFile>(hash) ?? new RealmFile { Hash = hash };

                usages.Add(new RealmNamedFileUsage(realmFile, file.Filename));
            }

            return usages;
        }

        /// <summary>
        /// Copies a single file into the content-addressed file store, returning its hash.
        /// </summary>
        private string storeFile(ManageFile file)
        {
            Directory.CreateDirectory(storage.FileStorePath);

            string temporary = System.IO.Path.Combine(storage.FileStorePath, $@"manage-{Guid.NewGuid():N}.tmp");
            string hash;

            try
            {
                using (var sha = SHA256.Create())
                {
                    using (Stream input = file.Open())
                    using (Stream output = File.Create(temporary))
                    {
                        byte[] buffer = new byte[81920];
                        int read;

                        while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
                        {
                            sha.TransformBlock(buffer, 0, read, null, 0);
                            output.Write(buffer, 0, read);
                        }
                    }

                    sha.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
                    hash = Convert.ToHexStringLower(sha.Hash!);
                }

                string destination = storage.GetFilePath(hash);

                if (File.Exists(destination))
                {
                    File.Delete(temporary);
                }
                else
                {
                    Directory.CreateDirectory(System.IO.Path.GetDirectoryName(destination)!);
                    File.Move(temporary, destination);
                }
            }
            catch
            {
                if (File.Exists(temporary))
                    File.Delete(temporary);

                throw;
            }

            return hash;
        }

        private static BeatmapInfo? createBeatmap(Realm realm, byte[] content)
        {
            IBeatmap decoded;

            using (var memory = new MemoryStream(content))
            using (var reader = new LineBufferedReader(memory, true))
            {
                if (reader.PeekLine() == null)
                    return null;

                decoded = Decoder.GetDecoder<Beatmap>(reader).Decode(reader);
            }

            var decodedInfo = decoded.BeatmapInfo;
            var decodedDifficulty = decodedInfo.Difficulty;
            var decodedMetadata = decoded.Metadata;

            RulesetInfo? ruleset = realm.All<RulesetInfo>().FirstOrDefault(r => r.OnlineID == decodedInfo.Ruleset.OnlineID);

            if (ruleset?.Available != true)
                return null;

            var difficulty = new BeatmapDifficulty
            {
                DrainRate = decodedDifficulty.DrainRate,
                CircleSize = decodedDifficulty.CircleSize,
                OverallDifficulty = decodedDifficulty.OverallDifficulty,
                ApproachRate = decodedDifficulty.ApproachRate,
                SliderMultiplier = decodedDifficulty.SliderMultiplier,
                SliderTickRate = decodedDifficulty.SliderTickRate,
            };

            var metadata = new BeatmapMetadata
            {
                Title = decodedMetadata.Title,
                TitleUnicode = decodedMetadata.TitleUnicode,
                Artist = decodedMetadata.Artist,
                ArtistUnicode = decodedMetadata.ArtistUnicode,
                Author =
                {
                    OnlineID = decodedMetadata.Author.OnlineID,
                    Username = decodedMetadata.Author.Username,
                },
                Source = decodedMetadata.Source,
                Tags = decodedMetadata.Tags,
                PreviewTime = decodedMetadata.PreviewTime,
                AudioFile = decodedMetadata.AudioFile,
                BackgroundFile = decodedMetadata.BackgroundFile,
            };

            return new BeatmapInfo(ruleset, difficulty, metadata)
            {
                Hash = Convert.ToHexStringLower(SHA256.HashData(content)),
                DifficultyName = decodedInfo.DifficultyName,
                OnlineID = decodedInfo.OnlineID,
                BeatDivisor = decodedInfo.BeatDivisor,
                MD5Hash = Convert.ToHexStringLower(MD5.HashData(content)),
                EndTimeObjectCount = decoded.HitObjects.Count(h => h is IHasDuration),
                TotalObjectCount = decoded.HitObjects.Count,
            };
        }

        private static string computeSetHash(IEnumerable<(string filename, byte[] content)> osuFiles)
        {
            using (var sha = SHA256.Create())
            {
                foreach ((_, byte[] content) in osuFiles.OrderBy(f => f.filename, StringComparer.Ordinal))
                    sha.TransformBlock(content, 0, content.Length, null, 0);

                sha.TransformFinalBlock(Array.Empty<byte>(), 0, 0);

                return Convert.ToHexStringLower(sha.Hash!);
            }
        }

        private static string computeSkinHash(IEnumerable<ManageFile> files)
        {
            var hashable = files.Where(f => f.Filename.EndsWith(@".ini", StringComparison.OrdinalIgnoreCase)
                                            || f.Filename.EndsWith(@".json", StringComparison.OrdinalIgnoreCase))
                                .OrderBy(f => f.Filename, StringComparer.Ordinal)
                                .ToList();

            if (hashable.Count == 0)
                return string.Empty;

            using (var sha = SHA256.Create())
            {
                foreach (ManageFile file in hashable)
                {
                    byte[] content = readAllBytes(file);
                    sha.TransformBlock(content, 0, content.Length, null, 0);
                }

                sha.TransformFinalBlock(Array.Empty<byte>(), 0, 0);

                return Convert.ToHexStringLower(sha.Hash!);
            }
        }

        private static byte[] readAllBytes(ManageFile file)
        {
            using (Stream stream = file.Open())
            using (var memory = new MemoryStream())
            {
                stream.CopyTo(memory);
                return memory.ToArray();
            }
        }

        private void addNamedFiles(List<ManageFile> result, IEnumerable<RealmNamedFileUsage>? files)
        {
            if (files == null)
                return;

            foreach (RealmNamedFileUsage file in files)
            {
                string path = storage.GetFilePath(file.File.Hash);

                if (File.Exists(path))
                    result.Add(ManageFile.FromPath(file.Filename, path));
            }
        }

        private HashSet<string> readDisabledRulesets()
        {
            var result = new HashSet<string>(StringComparer.Ordinal);

            try
            {
                JObject config = readRulesetConfig();

                if (config[nameof(RulesetManagementConfig.DisabledRulesets)] is JArray disabled)
                {
                    foreach (JToken token in disabled)
                    {
                        string? shortName = token.Value<string>(nameof(RulesetInfo.ShortName));

                        if (!string.IsNullOrEmpty(shortName))
                            result.Add(shortName);
                    }
                }
            }
            catch (Exception)
            {
                // A malformed configuration is treated as "nothing disabled".
            }

            return result;
        }

        private JObject readRulesetConfig()
        {
            string path = rulesetConfigPath;

            if (!File.Exists(path))
                return new JObject();

            try
            {
                return JObject.Parse(File.ReadAllText(path));
            }
            catch (Exception)
            {
                return new JObject();
            }
        }

        private string getRulesetVersion(RulesetInfo info)
        {
            if (string.IsNullOrEmpty(info.InstantiationInfo))
                return string.Empty;

            // "namespace.Type, Assembly" - the assembly name maps to the file the ruleset was loaded from.
            string assemblyName = info.InstantiationInfo.Split(',').Last().Trim();

            foreach (string directory in new[] { System.IO.Path.Combine(Path, @"rulesets"), Path })
            {
                string candidate = System.IO.Path.Combine(directory, $@"{assemblyName}.dll");

                if (!File.Exists(candidate))
                    continue;

                try
                {
                    return FileVersionInfo.GetVersionInfo(candidate).FileVersion ?? string.Empty;
                }
                catch (Exception)
                {
                    // Version information is unavailable on this platform.
                }
            }

            return string.Empty;
        }

        private static Dictionary<string, string> buildBeatmapLookup(Realm realm, CancellationToken cancellationToken)
        {
            var result = new Dictionary<string, string>(StringComparer.Ordinal);

            foreach (BeatmapInfo beatmap in realm.All<BeatmapInfo>())
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (string.IsNullOrEmpty(beatmap.MD5Hash))
                    continue;

                result[beatmap.MD5Hash] = $@"{beatmap.Metadata?.Artist} - {beatmap.Metadata?.Title} [{beatmap.DifficultyName}]";
            }

            return result;
        }

        private static IEnumerable<Guid> parseKeys(IEnumerable<string> keys)
        {
            foreach (string key in keys)
            {
                if (Guid.TryParse(key, out Guid id))
                    yield return id;
            }
        }

        private static string shortId(Guid id) => id.ToString().Substring(0, 8);

    }
}
