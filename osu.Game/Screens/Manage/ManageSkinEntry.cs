// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

namespace osu.Game.Screens.Manage
{
    /// <summary>
    /// A skin of one installation.
    /// </summary>
    public class ManageSkinEntry
    {
        public string Key { get; init; } = string.Empty;

        public string Name { get; init; } = string.Empty;

        public string Creator { get; init; } = string.Empty;

        /// <summary>
        /// Whether the skin ships with the client rather than being installed by the user.
        /// </summary>
        public bool BuiltIn { get; init; }

        public string SearchText { get; init; } = string.Empty;
    }
}
