// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.UserInterface;
using osu.Framework.Localisation;
using osu.Game.Overlays;
using osuTK;
using osuTK.Graphics;

namespace osu.Game.Graphics.UserInterface
{
    /// <summary>
    /// The style of tab control used by the top bar of screens which are laid out like the editor: flat, with the tabs
    /// packed against each other and without an overflow dropdown.
    /// </summary>
    /// <remarks>
    /// The label of each tab is taken from the <typeparamref name="T"/> value itself, so an enum carrying
    /// <see cref="LocalisableDescriptionAttribute"/> on its members is all an inheriting screen has to provide.
    /// </remarks>
    public partial class MenuBarTabControl<T> : OsuTabControl<T>
    {
        /// <summary>
        /// The padding between the label of a tab and its edges.
        /// </summary>
        protected virtual float TabPadding => 10;

        public MenuBarTabControl()
        {
            AutoSizeAxes = Axes.X;
            RelativeSizeAxes = Axes.Y;

            TabContainer.RelativeSizeAxes &= ~Axes.X;
            TabContainer.AutoSizeAxes = Axes.X;
            TabContainer.Spacing = Vector2.Zero;
        }

        [BackgroundDependencyLoader]
        private void load(OverlayColourProvider colourProvider)
        {
            AccentColour = colourProvider.Light3;

            AddInternal(new Box
            {
                RelativeSizeAxes = Axes.Both,
                Colour = colourProvider.Background2,
            });
        }

        protected override Dropdown<T> CreateDropdown() => null!;

        protected override TabItem<T> CreateTabItem(T value) => new TabItem(value, TabPadding);

        private partial class TabItem : OsuTabItem
        {
            private readonly Box background;
            private Color4 backgroundIdleColour;
            private Color4 backgroundHoverColour;

            public TabItem(T value, float padding)
                : base(value)
            {
                Text.Margin = new MarginPadding(padding);
                Text.Anchor = Anchor.CentreLeft;
                Text.Origin = Anchor.CentreLeft;

                Text.Font = OsuFont.UI;

                Add(background = new Box
                {
                    RelativeSizeAxes = Axes.Both,
                    Depth = float.MaxValue,
                });

                // the highlight under the active tab is replaced by the background colour change below.
                Bar.Expire();
            }

            [BackgroundDependencyLoader]
            private void load(OverlayColourProvider colourProvider)
            {
                backgroundIdleColour = colourProvider.Background2;
                backgroundHoverColour = colourProvider.Background1;
            }

            protected override void LoadComplete()
            {
                base.LoadComplete();
                background.Colour = backgroundIdleColour;
            }

            protected override void FadeHovered()
            {
                base.FadeHovered();
                background.FadeColour(backgroundHoverColour, TRANSITION_LENGTH, Easing.OutQuint);
            }

            protected override void FadeUnhovered()
            {
                base.FadeUnhovered();
                background.FadeColour(backgroundIdleColour, TRANSITION_LENGTH, Easing.OutQuint);
            }
        }
    }
}
