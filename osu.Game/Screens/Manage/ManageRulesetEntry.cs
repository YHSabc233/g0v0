// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

namespace osu.Game.Screens.Manage
{
    /// <summary>
    /// A ruleset of one installation.
    /// </summary>
    public class ManageRulesetEntry
    {
        public string Key { get; init; } = string.Empty;

        public string ShortName { get; init; } = string.Empty;

        public string Name { get; init; } = string.Empty;

        /// <summary>
        /// The assembly version of the ruleset, if it could be determined.
        /// </summary>
        public string Version { get; init; } = string.Empty;

        public int OnlineID { get; init; } = -1;

        /// <summary>
        /// Whether the installation will load this ruleset.
        /// </summary>
        public bool Enabled { get; set; }

        /// <summary>
        /// Whether the installation allows the ruleset to be enabled or disabled at all.
        /// </summary>
        /// <remarks>
        /// osu!stable loads every ruleset assembly which is present, so the state cannot be changed there.
        /// </remarks>
        public bool CanToggle { get; init; }

        public string SearchText { get; init; } = string.Empty;
    }
}
