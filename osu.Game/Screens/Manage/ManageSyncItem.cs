// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

namespace osu.Game.Screens.Manage
{
    /// <summary>
    /// An entry which exists on only one of the two sides, as listed by the sync preview.
    /// </summary>
    public class ManageSyncItem
    {
        public string Key { get; init; } = string.Empty;

        public string Name { get; init; } = string.Empty;

        public bool Conflict { get; init; }
    }
}
