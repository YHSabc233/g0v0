// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using osu.Framework.Localisation;
using osu.Game.IO;
using osu.Game.Localisation;

namespace osu.Game.Screens.Manage
{
    /// <summary>
    /// The reasons a directory can be rejected as an installation.
    /// </summary>
    public enum ManageInstanceValidationError
    {
        None,
        DirectoryMissing,

        /// <summary>
        /// The directory is not an osu!stable installation (or does not look like one).
        /// </summary>
        NotStable,

        /// <summary>
        /// The directory is not a g0v0!/lazer installation (or does not look like one).
        /// </summary>
        NotLazer,

        /// <summary>
        /// The database of the installation is currently open, by another client or by another pane.
        /// </summary>
        DatabaseInUse,
    }

    /// <summary>
    /// One side of the manage screen: an installation which content can be read from and written to.
    /// </summary>
    public abstract partial class ManageInstance : IDisposable
    {
        /// <summary>
        /// The root directory of the installation.
        /// </summary>
        public string Path { get; }

        public ManageInstanceKind Kind { get; }

        /// <summary>
        /// The version of the client the installation belongs to, when it is the one currently running.
        /// </summary>
        public string? RunningClientVersion { get; init; }

        /// <summary>
        /// Whether the installation is the one the running client is using.
        /// </summary>
        public virtual bool IsRunning => false;

        /// <summary>
        /// Whether the installation supports hiding individual difficulties.
        /// </summary>
        public virtual bool SupportsDifficultyVisibility => false;

        /// <summary>
        /// Whether the installation allows the ruleset to be enabled or disabled at all.
        /// </summary>
        public virtual bool SupportsRulesetToggle => false;

        /// <summary>
        /// Whether entries of the given content category can be written into this installation.
        /// </summary>
        public virtual bool SupportsWriting(ManageContentType content) => false;

        public virtual bool SupportsDeleting(ManageContentType content) => false;

        /// <summary>
        /// Writes a batch of entries which all belong to the same content category into this installation.
        /// </summary>
        public virtual Task<ManageWriteResult> WriteAsync(IReadOnlyList<ManageTransferItem> items, IProgress<float>? progress, CancellationToken cancellationToken)
            => throw new NotSupportedException($@"Writing to a {Kind} installation is not supported.");

        protected ManageInstance(ManageInstanceKind kind, string path)
        {
            Kind = kind;
            Path = path;
        }

        /// <summary>
        /// Whether the content category can be moved between installations at all.
        /// </summary>
        public static bool SupportsTransfer(ManageContentType content)
#if DEBUG
            => content is not (ManageContentType.Statistics or ManageContentType.Settings);
#else
            => content is not ManageContentType.Statistics;
#endif

        /// <summary>
        /// Guesses the kind of installation stored in a directory.
        /// </summary>
        public static ManageInstanceKind? DetectKind(string path) => DetectKind(path, default);

        /// <summary>
        /// Guesses the kind of installation stored in a directory.
        /// </summary>
        /// <remarks>
        /// The installation of the running client is always a lazer one, even when its database is named after a schema
        /// version rather than plainly <c>client.realm</c>, as development builds do.
        /// </remarks>
        public static ManageInstanceKind? DetectKind(string path, in ManageInstanceEnvironment environment)
        {
            if (!Directory.Exists(path))
                return null;

            if (environment.Owns(path) || LazerManageInstance.IsUsableRoot(path))
                return ManageInstanceKind.Lazer;

            if (StableManageInstance.IsUsableRoot(path))
                return ManageInstanceKind.Stable;

            return null;
        }

        /// <summary>
        /// Whether two paths point at the same directory.
        /// </summary>
        public static bool IsSameDirectory(string? first, string? second)
        {
            if (string.IsNullOrEmpty(first) || string.IsNullOrEmpty(second))
                return false;

            return string.Equals(normalise(first!), normalise(second!), pathComparison);

            static string normalise(string path)
            {
                try
                {
                    return System.IO.Path.TrimEndingDirectorySeparator(System.IO.Path.GetFullPath(path));
                }
                catch (Exception)
                {
                    return System.IO.Path.TrimEndingDirectorySeparator(path);
                }
            }
        }

        private static StringComparison pathComparison => OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

        /// <summary>
        /// The message to show for a rejected directory.
        /// </summary>
        public static LocalisableString DescribeError(ManageInstanceValidationError error) => error switch
        {
            ManageInstanceValidationError.DirectoryMissing => ManageScreenStrings.DirectoryMissing,
            ManageInstanceValidationError.DatabaseInUse => ManageScreenStrings.DirectoryInUse,
            _ => ManageScreenStrings.DirectoryNotInstallation,
        };

        /// <summary>
        /// Creates an instance for a directory, validating that it can actually be used.
        /// </summary>
        public static ManageInstance? Create(ManageInstanceKind kind, string path, out ManageInstanceValidationError error)
            => Create(kind, path, out error, default);

        /// <summary>
        /// Creates an instance for a directory, validating that it can actually be used.
        /// </summary>
        /// <param name="kind">The kind of installation expected in the directory.</param>
        /// <param name="path">The root directory of the installation.</param>
        /// <param name="error">Why the directory was rejected, when it was.</param>
        /// <param name="environment">What the running client knows about itself.</param>
        public static ManageInstance? Create(ManageInstanceKind kind, string path, out ManageInstanceValidationError error, in ManageInstanceEnvironment environment)
        {
            error = ManageInstanceValidationError.None;

            if (!Directory.Exists(path))
            {
                error = ManageInstanceValidationError.DirectoryMissing;
                return null;
            }

            switch (kind)
            {
                case ManageInstanceKind.Stable:
                    if (!StableManageInstance.IsUsableRoot(path))
                    {
                        error = ManageInstanceValidationError.NotStable;
                        return null;
                    }

                    return new StableManageInstance(path);

                case ManageInstanceKind.Lazer:
                    // The database of the running client is already open in this process, and can only be reached through the
                    // access which opened it. This has to be checked before the directory is inspected, as a development build
                    // keeps its database under a versioned filename.
                    if (environment.CreateRunning(path) is { } running)
                        return running;

                    if (!LazerManageInstance.IsUsableRoot(path))
                    {
                        error = ManageInstanceValidationError.NotLazer;
                        return null;
                    }

                    if (LazerStorage.IsDatabaseInUse(LazerStorage.GetDatabasePath(path)))
                    {
                        error = ManageInstanceValidationError.DatabaseInUse;
                        return null;
                    }

                    return new LazerManageInstance(path);

                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, null);
            }
        }

        /// <summary>
        /// Loads the summary shown by the statistics tab.
        /// </summary>
        /// <param name="progress">Receives partially populated statistics as the scan advances.</param>
        /// <param name="cancellationToken">Cancels the scan.</param>
        public abstract Task<ManageStatistics> LoadStatisticsAsync(IProgress<ManageStatistics>? progress, CancellationToken cancellationToken);

        public abstract Task<List<ManageBeatmapSetEntry>> LoadBeatmapSetsAsync(CancellationToken cancellationToken);

        public abstract Task<List<ManageSkinEntry>> LoadSkinsAsync(CancellationToken cancellationToken);

        public abstract Task<List<ManageCollectionEntry>> LoadCollectionsAsync(CancellationToken cancellationToken);

        public abstract Task<List<ManageScoreEntry>> LoadScoresAsync(CancellationToken cancellationToken);

        public abstract Task<List<ManageRulesetEntry>> LoadRulesetsAsync(CancellationToken cancellationToken);

        public abstract Task<List<ManageSettingEntry>> LoadSettingsAsync(CancellationToken cancellationToken);

        /// <summary>
        /// Loads the entries of a content category, boxed into the shared <see cref="object"/> list type.
        /// </summary>
        public async Task<IReadOnlyList<object>> LoadAsync(ManageContentType content, CancellationToken cancellationToken)
        {
            switch (content)
            {
                case ManageContentType.Beatmaps:
                    return await LoadBeatmapSetsAsync(cancellationToken).ConfigureAwait(false);

                case ManageContentType.Skins:
                    return await LoadSkinsAsync(cancellationToken).ConfigureAwait(false);

                case ManageContentType.Collections:
                    return await LoadCollectionsAsync(cancellationToken).ConfigureAwait(false);

                case ManageContentType.Replays:
                    return await LoadScoresAsync(cancellationToken).ConfigureAwait(false);

                case ManageContentType.Rulesets:
                    return await LoadRulesetsAsync(cancellationToken).ConfigureAwait(false);

#if DEBUG
                case ManageContentType.Settings:
                    return await LoadSettingsAsync(cancellationToken).ConfigureAwait(false);
#endif
                default:
                    throw new ArgumentOutOfRangeException(nameof(content), content, null);
            }
        }

        /// <summary>
        /// The files which make up a single entry, used when transferring or exporting it.
        /// </summary>
        /// <remarks>
        /// Returns an empty list for entries which are not file based (such as collections).
        /// </remarks>
        public abstract Task<List<ManageFile>> GetFilesAsync(ManageContentType content, string key, CancellationToken cancellationToken);

        /// <summary>
        /// Hides or shows a single difficulty.
        /// </summary>
        public virtual Task SetDifficultyHiddenAsync(ManageBeatmapSetEntry set, ManageDifficultyEntry difficulty, bool hidden, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        /// <summary>
        /// Permanently removes the referenced entries from the installation.
        /// </summary>
        public abstract Task DeleteAsync(ManageContentType content, IReadOnlyCollection<string> keys, CancellationToken cancellationToken);

        /// <summary>
        /// Enables or disables a ruleset.
        /// </summary>
        public virtual Task SetRulesetEnabledAsync(string shortName, bool enabled, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        /// <summary>
        /// Removes a single beatmap from a collection, keeping the collection itself.
        /// </summary>
        public virtual Task RemoveFromCollectionAsync(ManageCollectionEntry collection, string hash, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        /// <summary>
        /// Writes a new value for a configuration entry.
        /// </summary>
        public abstract Task SetSettingValueAsync(ManageSettingEntry entry, string value, CancellationToken cancellationToken);

        public abstract void Dispose();
    }
}
