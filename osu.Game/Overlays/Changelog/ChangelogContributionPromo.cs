// Copyright (c) ppy Pty Ltd <contact@ppy.sh> & GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE & LICENCE-OSU file in the repository root for full licence text.

using System;
using osu.Framework.Allocation;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Effects;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Game.Graphics;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.Sprites;
using osu.Game.Localisation;
using osu.Game.Online.Chat;
using osuTK;
using osuTK.Graphics;

namespace osu.Game.Overlays.Changelog
{
    /// <summary>
    /// Prompts the reader to contribute to g0v0! through bug reports, feature requests or pull requests.
    /// </summary>
    public partial class ChangelogContributionPromo : CompositeDrawable
    {
        public ChangelogContributionPromo()
        {
            RelativeSizeAxes = Axes.X;
            AutoSizeAxes = Axes.Y;
            Padding = new MarginPadding
            {
                Vertical = 20,
                Horizontal = WaveOverlayContainer.HORIZONTAL_PADDING,
            };
        }

        [BackgroundDependencyLoader]
        private void load(OverlayColourProvider colourProvider)
        {
            ContributionPromoLinkFlowContainer contributionLinkText;

            InternalChildren = new Drawable[]
            {
                new Container
                {
                    RelativeSizeAxes = Axes.X,
                    AutoSizeAxes = Axes.Y,
                    Masking = true,
                    CornerRadius = 6,
                    EdgeEffect = new EdgeEffectParameters
                    {
                        Type = EdgeEffectType.Shadow,
                        Colour = Color4.Black.Opacity(0.25f),
                        Offset = new Vector2(0, 1),
                        Radius = 3,
                    },
                    Children = new Drawable[]
                    {
                        new Box
                        {
                            RelativeSizeAxes = Axes.Both,
                            Colour = colourProvider.Background5,
                        },
                        new Container
                        {
                            RelativeSizeAxes = Axes.X,
                            Height = 200,
                            Padding = new MarginPadding { Horizontal = 75 },
                            Children = new Drawable[]
                            {
                                new FillFlowContainer
                                {
                                    RelativeSizeAxes = Axes.X,
                                    AutoSizeAxes = Axes.Y,
                                    Direction = FillDirection.Vertical,
                                    Anchor = Anchor.CentreLeft,
                                    Origin = Anchor.CentreLeft,
                                    Children = new Drawable[]
                                    {
                                        new OsuSpriteText
                                        {
                                            Text = ChangelogStrings.PromotionText,
                                            Font = OsuFont.GetFont(size: 20, weight: FontWeight.SemiBold),
                                            Margin = new MarginPadding { Bottom = 20 },
                                        },
                                        new OsuTextFlowContainer(t =>
                                        {
                                            t.Font = t.Font.With(size: 16);
                                        })
                                        {
                                            Text = ChangelogStrings.ContributionText,
                                            Margin = new MarginPadding { Bottom = 10 },
                                            RelativeSizeAxes = Axes.X,
                                            AutoSizeAxes = Axes.Y,
                                        },
                                        contributionLinkText = new ContributionPromoLinkFlowContainer(t =>
                                        {
                                            t.Font = t.Font.With(size: 16);
                                        })
                                        {
                                            RelativeSizeAxes = Axes.X,
                                            AutoSizeAxes = Axes.Y,
                                        },
                                    },
                                },
                            }
                        },
                    }
                },
            };

            contributionLinkText.AddLink(ChangelogStrings.SeeContributionGuideLink, @"https://docs.g0v0.top/lazer/development/core", t => t.Font = t.Font.With(weight: FontWeight.Bold));
        }

        private partial class ContributionPromoLinkFlowContainer : LinkFlowContainer
        {
            public ContributionPromoLinkFlowContainer(Action<SpriteText> defaultCreationParameters)
                : base(defaultCreationParameters)
            {
            }

            protected override DrawableLinkCompiler CreateLinkCompiler(ITextPart textPart) => new ContributionPromoLinkCompiler(textPart);

            private partial class ContributionPromoLinkCompiler : DrawableLinkCompiler
            {
                public ContributionPromoLinkCompiler(ITextPart part)
                    : base(part)
                {
                }

                [BackgroundDependencyLoader]
                private void load(OsuColour colour)
                {
                    IdleColour = colour.G0V0ThemeColour;
                    HoverColour = Color4.White;
                }
            }
        }
    }
}
