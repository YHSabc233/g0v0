// Copyright (c) ppy Pty Ltd <contact@ppy.sh> & GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE & LICENCE-OSU file in the repository root for full licence text.

using osu.Framework.Allocation;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Colour;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Game.Graphics.Backgrounds;
using osu.Game.Overlays;

namespace osu.Game.Screens.OnlinePlay.Matchmaking.Match
{
    public partial class MatchmakingBackgroundScreen : BackgroundScreen
    {
        private readonly OverlayColourProvider colourProvider;

        public MatchmakingBackgroundScreen(OverlayColourProvider colourProvider)
        {
            this.colourProvider = colourProvider;
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            InternalChild = new Container
            {
                RelativeSizeAxes = Axes.Both,
                Children = new Drawable[]
                {
                    new Box
                    {
                        RelativeSizeAxes = Axes.Both,
                        Colour = ColourInfo.GradientVertical(colourProvider.Dark2, colourProvider.Dark4),
                    },
                    new TrianglesV2
                    {
                        RelativeSizeAxes = Axes.Both,
                        ScaleAdjust = 2.2f,
                        SpawnRatio = 0.8f,
                        Velocity = 0.25f,
                        Colour = ColourInfo.GradientVertical(colourProvider.Light2.Opacity(0.22f), colourProvider.Dark1.Opacity(0.06f)),
                    },
                },
            };
        }
    }
}
