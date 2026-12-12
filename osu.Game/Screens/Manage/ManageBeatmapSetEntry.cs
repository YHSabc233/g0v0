// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using System.Linq;

namespace osu.Game.Screens.Manage
{
    /// <summary>
    /// A beatmap set of one installation.
    /// </summary>
    public class ManageBeatmapSetEntry
    {
        /// <summary>
        /// The identifier of the set within its installation.
        /// </summary>
        public string Key { get; init; } = string.Empty;

        /// <summary>
        /// The numeric identifier shown in the list, or an empty string when the installation does not record one.
        /// </summary>
        /// <remarks>
        /// osu!stable names the folder of a set after this identifier, but sets which were never submitted are stored in
        /// a folder named after their artist and title only.
        /// </remarks>
        public string DisplayID { get; init; } = string.Empty;

        public int OnlineID { get; init; } = -1;

        public string Title { get; init; } = string.Empty;

        public string Artist { get; init; } = string.Empty;

        public List<ManageDifficultyEntry> Difficulties { get; init; } = new List<ManageDifficultyEntry>();

        public string SearchText { get; init; } = string.Empty;

        /// <summary>
        /// The distinct rulesets covered by this set, in a stable order.
        /// </summary>
        public IEnumerable<string> Rulesets => Difficulties.Select(d => d.RulesetShortName).Distinct();
    }

    /// <summary>
    /// A single difficulty of a <see cref="ManageBeatmapSetEntry"/>.
    /// </summary>
    public class ManageDifficultyEntry
    {
        public string Key { get; init; } = string.Empty;

        public int OnlineID { get; init; } = -1;

        public string DifficultyName { get; init; } = string.Empty;

        public string MD5Hash { get; init; } = string.Empty;

        public string RulesetShortName { get; init; } = string.Empty;

        /// <summary>
        /// The user who mapped this difficulty, if it is known.
        /// </summary>
        public string Mapper { get; init; } = string.Empty;

        /// <summary>
        /// Whether the difficulty is hidden from song select.
        /// </summary>
        /// <remarks>
        /// Only installations which support hiding difficulties can change this.
        /// </remarks>
        public bool Hidden { get; set; }

        public string SearchText { get; init; } = string.Empty;
    }
}
