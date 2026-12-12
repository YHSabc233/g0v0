// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

namespace osu.Game.Screens.Manage
{
    /// <summary>
    /// One difference the user confirmed in the sync preview.
    /// </summary>
    public class ManageSyncSelection
    {
        public string Key { get; init; } = string.Empty;

        /// <summary>
        /// Whether the entry only exists in the left pane, and therefore has to be copied to the right one.
        /// </summary>
        public bool FromLeft { get; init; }
    }
}
