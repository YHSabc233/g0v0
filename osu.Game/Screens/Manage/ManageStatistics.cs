// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;

namespace osu.Game.Screens.Manage
{
    /// <summary>
    /// A summarized view of an installation, shown by the statistics tab.
    /// </summary>
    public class ManageStatistics
    {
        /// <summary>
        /// The version of the client which owns the installation, if it could be determined.
        /// </summary>
        public string? ClientVersion { get; set; }

        /// <summary>
        /// The version of the installation's database, if it has one.
        /// </summary>
        public string? DatabaseVersion { get; set; }

        public int BeatmapSets { get; set; }

        public int Difficulties { get; set; }

        public int Skins { get; set; }

        public int Collections { get; set; }

        public int Replays { get; set; }

        public int Rulesets { get; set; }

        public long StorageBytes { get; set; }

        /// <summary>
        /// Whether every counter above has been populated.
        /// </summary>
        /// <remarks>
        /// The statistics tab fills in counters as they become available, so that a large installation does not keep the
        /// whole pane empty while it is being scanned.
        /// </remarks>
        public bool IsComplete { get; set; }

        public IEnumerable<(ManageContentType Content, int Count)> GetCounts()
        {
            yield return (ManageContentType.Beatmaps, BeatmapSets);
            yield return (ManageContentType.Skins, Skins);
            yield return (ManageContentType.Collections, Collections);
            yield return (ManageContentType.Replays, Replays);
            yield return (ManageContentType.Rulesets, Rulesets);
        }
    }
}
