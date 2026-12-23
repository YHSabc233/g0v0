// Copyright (c) ppy Pty Ltd <contact@ppy.sh> & GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE & LICENCE-OSU file in the repository root for full licence text.

using System.Linq;
using osu.Framework.Graphics;
using osu.Game.Graphics.UserInterface;
using osu.Game.Screens.Footer;
using osu.Game.Skinning;
using osuTK;

namespace osu.Game.Screens.RankingV2.Argon
{
    internal partial class ArgonResultsLayout : DefaultSkinComponentsContainer
    {
        public ArgonResultsLayout()
            : base(container =>
            {
                var leftWedgePosition = new Vector2(-ShearedButton.CORNER_RADIUS);
                static Vector2 offset(float y) => new Vector2(-y * OsuGame.SHEAR.X, y);

                container.OfType<ArgonBeatmapInfoPanel>().First().Position = leftWedgePosition;
                container.OfType<ArgonPlayerInfoPanel>().First().Position = leftWedgePosition + offset(161);
                container.OfType<ArgonTotalScorePanel>().First().Position = leftWedgePosition + offset(233);
                container.OfType<ArgonScoreStatisticsGrid>().First().Position = new Vector2(20, 354);

                var scoreRankDisplay = container.OfType<ArgonScoreRankDisplay>().First();
                scoreRankDisplay.Anchor = Anchor.CentreRight;
                scoreRankDisplay.Origin = Anchor.CentreRight;
                scoreRankDisplay.Position = new Vector2(0, -ScreenFooter.HEIGHT / 2f);

                foreach (var d in container.OfType<ISerialisableDrawable>())
                    d.UsesFixedAnchor = true;
            })
        {
            AddRange([
                new ArgonScoreRankDisplay(),
                new ArgonBeatmapInfoPanel(),
                new ArgonPlayerInfoPanel(),
                new ArgonTotalScorePanel(),
                new ArgonScoreStatisticsGrid(),
                new ArgonResultsFooter(),
            ]);
        }
    }
}
