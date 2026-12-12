// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.
using System;
using System.Linq;

namespace osu.Game.Screens.Manage
{
    /// <summary>
    /// How the entries of two installations are matched against each other when the two sides are compared.
    /// </summary>
    /// <remarks>
    /// The keys of an entry are only unique within the installation it comes from, so the comparison has to fall back
    /// to what the entry actually describes.
    /// </remarks>
    public static class ManageTransferIdentity
    {
        /// <summary>
        /// The identifier two entries of the same category are considered equal by, or <see langword="null"/> when the
        /// category has no identity which can be compared.
        /// </summary>
        public static string? Get(ManageContentType content, object entry)
        {
            switch (content)
            {
                case ManageContentType.Beatmaps when entry is ManageBeatmapSetEntry set:
                    return set.Difficulties.Count > 0 && set.Difficulties.All(d => !string.IsNullOrEmpty(d.MD5Hash))
                        ? $@"beatmap:{string.Join('|', set.Difficulties.Select(d => d.MD5Hash).Order(StringComparer.Ordinal))}"
                        : null;

                case ManageContentType.Skins when entry is ManageSkinEntry skin:
                    return $@"skin:{normalise(skin.Name)}";

                case ManageContentType.Collections when entry is ManageCollectionEntry collection:
                    return $@"collection:{collection.Name}|{string.Join('|', collection.Beatmaps.Select(b => b.Hash).Distinct().Order(StringComparer.Ordinal))}";

                case ManageContentType.Replays when entry is ManageScoreEntry score:
                    return $@"replay:{normalise(score.BeatmapDescription)}|{normalise(score.Player)}|{score.Date:O}";

                case ManageContentType.Rulesets when entry is ManageRulesetEntry ruleset:
                    return $@"ruleset:{normalise(ruleset.ShortName)}";

                default:
                    return null;
            }
        }

        private static string normalise(string value) => value.Trim().ToLowerInvariant();
    }
}
