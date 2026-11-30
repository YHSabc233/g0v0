// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Linq;
using osu.Game.Skinning;

namespace osu.Game.Screens.Ranking
{
    public static class LegacyRankingLayout
    {
        public const float HEIGHT = 768;

        /// <summary>
        /// Narrower windows scale down to fit it.
        /// </summary>
        public const float MIN_WIDTH = 1024;

        private static readonly float[] standard_widths = { 1024, 1229, 1366, 1792 };

        /// <summary>
        /// The window width a skin's results screen art was drawn for, or <c>null</c> when it fits any width.
        /// </summary>
        /// <remarks>
        /// Such skins are laid out at that width instead of the window's, scaled to fit it.
        /// </remarks>
        public static float? GetDesignWidth(ISkin skin)
        {
            float width = 0;

            var panel = skin.GetStableTexture(@"ranking-panel");
            if (panel != null)
                width = Math.Max(width, panel.DisplayWidth);

            var title = skin.GetStableTexture(@"ranking-title");
            if (title != null)
                width = Math.Max(width, title.DisplayWidth + 20 * 1.6f);

            if (width <= MIN_WIDTH * 1.04f || width > standard_widths[^1] * 1.04f)
                return null;

            float nearest = standard_widths.MinBy(w => Math.Abs(w - width));
            return Math.Abs(nearest - width) / nearest < 0.04f ? nearest : width;
        }
    }
}
