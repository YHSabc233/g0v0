// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Linq;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Colour;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Localisation;
using osu.Game.Graphics;
using osu.Game.Graphics.Sprites;
using osu.Game.Screens.Select;
using osuTK;
using osuTK.Graphics;

namespace osu.Game.Screens.Play
{
    public partial class LegacyMissingTexture : CompositeDrawable
    {
        private const float scale = 1.6f;

        private readonly Box flash;

        public LegacyMissingTexture(string textureName, LocalisableString text, Color4 colour, Vector2 size)
        {
            Size = size;
            Masking = true;
            CornerRadius = 10 * scale;
            BorderThickness = 2 * scale;
            BorderColour = colour;

            InternalChildren = new Drawable[]
            {
                new Box
                {
                    RelativeSizeAxes = Axes.Both,
                    Colour = ColourInfo.GradientVertical(colour.Opacity(0.55f), colour.Darken(0.6f).Opacity(0.55f)),
                },
                // diagonal stripes, so it reads as a stand-in rather than a finished button.
                new Container
                {
                    RelativeSizeAxes = Axes.Both,
                    Alpha = 0.08f,
                    ChildrenEnumerable = Enumerable.Range(0, 16).Select(i => new Box
                    {
                        Anchor = Anchor.CentreLeft,
                        Origin = Anchor.Centre,
                        RelativePositionAxes = Axes.X,
                        X = i / 15f,
                        Width = 6 * scale,
                        Height = 200 * scale,
                        Rotation = 35,
                    }),
                },
                new FillFlowContainer
                {
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    AutoSizeAxes = Axes.Both,
                    Direction = FillDirection.Vertical,
                    Children = new Drawable[]
                    {
                        new OsuSpriteText
                        {
                            Anchor = Anchor.TopCentre,
                            Origin = Anchor.TopCentre,
                            Text = text,
                            Font = LegacyFonts.Get(22 * scale, FontWeight.Bold),
                            Shadow = true,
                        },
                        new OsuSpriteText
                        {
                            Anchor = Anchor.TopCentre,
                            Origin = Anchor.TopCentre,
                            Text = $@"{textureName}.png",
                            Font = OsuFont.GetFont(Typeface.Figtree, size: 9 * scale),
                            Alpha = 0.6f,
                        },
                    },
                },
                flash = new Box
                {
                    RelativeSizeAxes = Axes.Both,
                    Blending = BlendingParameters.Additive,
                    Alpha = 0,
                },
            };
        }

        public void Flash() => flash.FadeOutFromOne(400);
    }
}
