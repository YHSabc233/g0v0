// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;

namespace osu.Game.Screens.Manage
{
    /// <summary>
    /// A beatmap collection of one installation.
    /// </summary>
    public class ManageCollectionEntry
    {
        public string Key { get; init; } = string.Empty;

        public string Name { get; init; } = string.Empty;

        /// <summary>
        /// The beatmaps contained by the collection, as far as they could be resolved.
        /// </summary>
        public List<ManageCollectionBeatmapEntry> Beatmaps { get; init; } = new List<ManageCollectionBeatmapEntry>();

        /// <summary>
        /// The number of beatmaps the collection references.
        /// </summary>
        /// <remarks>
        /// Collections store hashes, so this can be larger than <see cref="Beatmaps"/> when the installation does not
        /// contain (or no longer contains) the referenced beatmaps.
        /// </remarks>
        public int BeatmapCount { get; init; }

        public string SearchText { get; init; } = string.Empty;
    }

    /// <summary>
    /// A beatmap referenced by a <see cref="ManageCollectionEntry"/>.
    /// </summary>
    public class ManageCollectionBeatmapEntry
    {
        /// <summary>
        /// The <c>.osu</c> file hash of the beatmap.
        /// </summary>
        public string Hash { get; init; } = string.Empty;

        /// <summary>
        /// A human readable description of the beatmap, or the hash when it could not be resolved.
        /// </summary>
        public string Description { get; init; } = string.Empty;
    }
}
