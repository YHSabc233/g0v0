// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Game.Screens.RankingV2.Argon;
using osu.Game.Screens.RankingV2.Legacy;
using osu.Game.Skinning;

namespace osu.Game.Screens.RankingV2
{
    /// <summary>
    /// What kind of results screen a skin's layout presents. The rest of the game (toolbar, aspect ratio, cursor, background)
    /// follows it, so it is read from the layout itself, before any of its components load.
    /// </summary>
    public enum ResultsPresentation
    {
        /// <summary>
        /// The score panel carousel with its statistics (<see cref="DefaultResultsDisplay"/>).
        /// </summary>
        Default,

        V2,

        Legacy,

        /// <summary>
        /// Any other arrangement of results components.
        /// </summary>
        Custom,

        Argon,
    }

    public static class ResultsPresentationExtensions
    {
        /// <summary>
        /// The presentation the solo results screen takes with the skins of <paramref name="source"/>, in the order its
        /// <see cref="GlobalSkinnableContainers.Results"/> layer looks them up: a layout saved by any skin first, then the first skin
        /// providing a default one.
        /// </summary>
        public static ResultsPresentation GetResultsPresentation(this ISkinSource source)
        {
            var sources = source.AllSources.ToArray();

            foreach (var skin in sources.OfType<Skin>())
            {
                if (skin.LayoutInfos.TryGetValue(GlobalSkinnableContainers.Results, out var layout)
                    && layout.TryGetDrawableInfo(null, out var components))
                {
                    return Classify(components.Select(c => c.Type));
                }
            }

            foreach (var skin in sources)
            {
                switch (skin)
                {
                    case LegacySkin:
                        return ResultsPresentation.Legacy;

                    case ArgonSkin:
                        return ResultsPresentation.V2;

                    case TrianglesSkin:
                        return ResultsPresentation.Default;
                }
            }

            return ResultsPresentation.Default;
        }

        /// <summary>
        /// The presentation of a layout made of components of the given types.
        /// </summary>
        public static ResultsPresentation Classify(IEnumerable<Type> componentTypes)
        {
            var types = componentTypes.ToArray();

            if (types.Any(t => typeof(V2ResultsDisplay).IsAssignableFrom(t)))
                return ResultsPresentation.V2;

            if (types.Any(t => typeof(DefaultResultsDisplay).IsAssignableFrom(t)))
                return ResultsPresentation.Default;

            if (types.Any(t => t.Namespace == typeof(LegacyRankingPanel).Namespace))
                return ResultsPresentation.Legacy;

            if (types.Contains(typeof(ArgonScoreRankDisplay)) && types.Contains(typeof(ArgonResultsFooter)))
                return ResultsPresentation.Argon;

            return ResultsPresentation.Custom;
        }
    }
}
