// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;

namespace osu.Game.Screens.Manage
{
    /// <summary>
    /// A single entry which is about to be written into another installation.
    /// </summary>
    public class ManageTransferItem
    {
        public ManageContentType Content { get; init; }

        /// <summary>
        /// The key of the entry in the source installation.
        /// </summary>
        public string Key { get; init; } = string.Empty;

        /// <summary>
        /// The human readable name of the entry, used to name the folder or file it is written to.
        /// </summary>
        public string Name { get; init; } = string.Empty;

        /// <summary>
        /// The files which make up the entry.
        /// </summary>
        public List<ManageFile> Files { get; init; } = new List<ManageFile>();

        public ManageBeatmapSetEntry? BeatmapSet { get; init; }

        public ManageSkinEntry? Skin { get; init; }

        public ManageCollectionEntry? Collection { get; init; }

        public ManageScoreEntry? Score { get; init; }

        public ManageRulesetEntry? Ruleset { get; init; }

        public static ManageTransferItem ForBeatmapSet(ManageBeatmapSetEntry set, List<ManageFile> files) => new ManageTransferItem
        {
            Content = ManageContentType.Beatmaps,
            Key = set.Key,
            Name = string.IsNullOrEmpty(set.Artist) ? set.Title : $@"{set.Artist} - {set.Title}",
            Files = files,
            BeatmapSet = set,
        };

        public static ManageTransferItem ForSkin(ManageSkinEntry skin, List<ManageFile> files) => new ManageTransferItem
        {
            Content = ManageContentType.Skins,
            Key = skin.Key,
            Name = skin.Name,
            Files = files,
            Skin = skin,
        };

        public static ManageTransferItem ForCollection(ManageCollectionEntry collection) => new ManageTransferItem
        {
            Content = ManageContentType.Collections,
            Key = collection.Key,
            Name = collection.Name,
            Collection = collection,
        };

        public static ManageTransferItem ForScore(ManageScoreEntry score, List<ManageFile> files) => new ManageTransferItem
        {
            Content = ManageContentType.Replays,
            Key = score.Key,
            Name = $@"{score.Player} - {score.BeatmapDescription}",
            Files = files,
            Score = score,
        };

        public static ManageTransferItem ForRuleset(ManageRulesetEntry ruleset, List<ManageFile> files) => new ManageTransferItem
        {
            Content = ManageContentType.Rulesets,
            Key = ruleset.Key,
            Name = ruleset.Name,
            Files = files,
            Ruleset = ruleset,
        };
    }
}
