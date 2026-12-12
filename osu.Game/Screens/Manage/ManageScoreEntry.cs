// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;

namespace osu.Game.Screens.Manage
{
    /// <summary>
    /// A stored replay of one installation.
    /// </summary>
    public class ManageScoreEntry
    {
        public string Key { get; init; } = string.Empty;

        public string BeatmapName { get; init; } = string.Empty;

        public string DifficultyName { get; init; } = string.Empty;

        public string Player { get; init; } = string.Empty;

        public string RulesetShortName { get; init; } = string.Empty;

        public DateTimeOffset Date { get; init; }

        public string SearchText { get; init; } = string.Empty;

        /// <summary>
        /// A single line description of the beatmap, used for entries which could not be resolved.
        /// </summary>
        public string BeatmapDescription => string.IsNullOrEmpty(DifficultyName) ? BeatmapName : $@"{BeatmapName} [{DifficultyName}]";
    }
}
