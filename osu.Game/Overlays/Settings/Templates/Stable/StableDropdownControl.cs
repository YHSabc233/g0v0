// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Graphics.UserInterface;
using osu.Framework.Input.Bindings;
using osu.Framework.Input.Events;
using osu.Framework.Localisation;
using osu.Game.Graphics;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.Sprites;
using osu.Game.Input.Bindings;
using osuTK;
using osuTK.Graphics;
using osuTK.Input;
using FrameworkMenu = osu.Framework.Graphics.UserInterface.Menu;
using M = osu.Game.Overlays.Settings.Templates.Stable.StableOptionsMetrics;

namespace osu.Game.Overlays.Settings.Templates.Stable
{
    /// <summary>
    /// The legacy dropdown: a flat translucent black box, its list opening over what is below it.
    /// </summary>
    public partial class StableDropdownControl<T> : Dropdown<T>, IKeyBindingHandler<GlobalAction>
    {
        /// <summary>
        /// How each item is named, if not by its own description.
        /// </summary>
        public Func<T, LocalisableString>? ItemLabel { get; init; }

        public float HeaderHeight => Header.DrawHeight;

        public Drawable CreateMenuProxy() => Menu.CreateProxy();

        public void CloseMenu() => Menu.Close();

        public event Action<MenuState> MenuStateChanged
        {
            add => Menu.StateChanged += value;
            remove => Menu.StateChanged -= value;
        }

        public bool OnPressed(KeyBindingPressEvent<GlobalAction> e)
        {
            if (e.Repeat)
                return false;

            if (e.Action == GlobalAction.Back && Menu.State == MenuState.Open)
            {
                Menu.Close();
                return true;
            }

            return false;
        }

        public void OnReleased(KeyBindingReleaseEvent<GlobalAction> e)
        {
        }

        protected override void UpdateAfterChildren()
        {
            base.UpdateAfterChildren();

            var viewport = this.FindClosestParent<SettingsPanel.SettingsSectionsContainer>();

            // outside the options, the list opens below, as tall as.
            if (viewport == null)
            {
                Menu.Y = HeaderHeight;
                return;
            }

            float top = ToLocalSpace(viewport.ToScreenSpace(Vector2.Zero)).Y;
            float bottom = ToLocalSpace(viewport.ToScreenSpace(new Vector2(0, viewport.DrawHeight))).Y;
            if (viewport.FixedHeader != null)
                top = Math.Max(top, ToLocalSpace(viewport.FixedHeader.ScreenSpaceDrawQuad.BottomLeft).Y);

            float below = Math.Max(0, bottom - HeaderHeight);
            float above = Math.Max(0, -top);
            bool upwards = below < 200 && above > below;
            float availableHeight = Math.Min(200, upwards ? above : below);
            Menu.MaxHeight = availableHeight;
            ((OptionsDropdownMenu)Menu).ConstrainHeight(availableHeight);
            // The framework's flow normally places the menu below the header. Override its final
            // position without changing the settings row's reserved height or moving following rows.
            Menu.Y = upwards ? -Menu.DrawHeight : HeaderHeight;
        }

        protected override LocalisableString GenerateItemText(T item) => ItemLabel != null ? ItemLabel(item) : base.GenerateItemText(item);

        protected override DropdownHeader CreateHeader() => new OptionsDropdownHeader();

        protected override DropdownMenu CreateMenu() => new OptionsDropdownMenu { MaxHeight = 200 };

        private partial class OptionsDropdownHeader : DropdownHeader
        {
            private readonly TruncatingSpriteText label;

            protected override LocalisableString Label
            {
                get => label.Text;
                set => label.Text = value;
            }

            public OptionsDropdownHeader()
            {
                RelativeSizeAxes = Axes.X;
                AutoSizeAxes = Axes.None;
                Height = M.DROPDOWN_HEIGHT;

                Masking = true;
                CornerRadius = 5;

                BackgroundColour = M.DROPDOWN_BACKGROUND;
                BackgroundColourHover = M.DROPDOWN_HIGHLIGHT;

                Foreground.Padding = new MarginPadding { Left = 3, Right = 6 };

                Children = new Drawable[]
                {
                    label = new TruncatingSpriteText
                    {
                        Anchor = Anchor.CentreLeft,
                        Origin = Anchor.CentreLeft,
                        RelativeSizeAxes = Axes.X,
                        Padding = new MarginPadding { Right = 16 },
                        Font = M.Font(M.DROPDOWN_FONT_SIZE),
                        Shadow = true,
                    },
                    new SpriteIcon
                    {
                        Anchor = Anchor.CentreRight,
                        Origin = Anchor.CentreRight,
                        Icon = FontAwesome.Solid.ChevronDown,
                        Size = new Vector2(M.Text(14) * 0.6f),
                    },
                };
            }

            protected override void LoadComplete()
            {
                base.LoadComplete();

                SearchBar.State.BindValueChanged(_ => updateSearchState(), true);
            }

            protected override bool OnHover(HoverEvent e)
            {
                bool result = base.OnHover(e);
                updateSearchState();
                return result;
            }

            protected override void OnHoverLost(HoverLostEvent e)
            {
                base.OnHoverLost(e);
                updateSearchState();
            }

            private void updateSearchState()
            {
                bool searching = SearchBar.State.Value == Visibility.Visible;
                label.Alpha = searching ? 0 : 1;
                BackgroundColour = searching ? M.DROPDOWN_OPTION_BACKGROUND : M.DROPDOWN_BACKGROUND;
                BackgroundColourHover = searching ? M.DROPDOWN_OPTION_BACKGROUND : M.DROPDOWN_HIGHLIGHT;
                Background.Colour = IsHovered ? BackgroundColourHover : BackgroundColour;
            }

            protected override DropdownSearchBar CreateSearchBar() => new OptionsDropdownSearchBar
            {
                Padding = new MarginPadding { Right = 22 },
            };

            private partial class OptionsDropdownSearchBar : DropdownSearchBar
            {
                protected override void PopIn() => this.FadeIn();

                protected override void PopOut() => this.FadeOut();

                protected override TextBox CreateTextBox() => new OptionsDropdownSearchTextBox
                {
                    PlaceholderText = @"type to search",
                };

                /// <summary>
                /// Dropdown has no search field.
                /// </summary>
                private partial class OptionsDropdownSearchTextBox : BasicTextBox
                {
                    protected override float LeftRightPadding => 3;

                    public OptionsDropdownSearchTextBox()
                    {
                        BackgroundFocused = Color4.Transparent;
                        BackgroundUnfocused = Color4.Transparent;
                        BackgroundCommit = Color4.Transparent;
                        CornerRadius = 5;
                        TextContainer.Height = 0.8f;
                    }

                    protected override bool OnKeyDown(KeyDownEvent e)
                    {
                        if (e.Key == Key.Escape)
                            return false;

                        return base.OnKeyDown(e);
                    }

                    protected override SpriteText CreatePlaceholder() => new OsuSpriteText
                    {
                        Anchor = Anchor.CentreLeft,
                        Origin = Anchor.CentreLeft,
                        Font = M.Font(M.DROPDOWN_FONT_SIZE),
                        Colour = Color4.White.Opacity(0.5f),
                    };

                    protected override Drawable GetDrawableCharacter(char c) => new OsuSpriteText
                    {
                        Text = c.ToString(),
                        Font = M.Font(M.DROPDOWN_FONT_SIZE),
                    };
                }
            }
        }

        private partial class OptionsDropdownMenu : DropdownMenu
        {
            private Vector2? targetSize;

            public OptionsDropdownMenu()
            {
                MaskingContainer.CornerRadius = 3;
                BackgroundColour = M.DROPDOWN_OPTION_BACKGROUND;
                Alpha = 0;
            }

            protected override void AnimateOpen() => this.FadeIn(200, Easing.OutQuint);

            protected override void AnimateClose() => this.FadeOut(200, Easing.OutQuint);

            public void ConstrainHeight(float maximum)
            {
                if (Height <= maximum && (targetSize == null || targetSize.Value.Y <= maximum))
                    return;

                // Cancel growth towards an obsolete viewport size as well as snapping existing overflow.
                this.ResizeHeightTo(Math.Min(Height, maximum));
                targetSize = null;
            }

            protected override void UpdateSize(Vector2 newSize)
            {
                if (newSize == targetSize)
                    return;

                targetSize = newSize;
                Width = newSize.X;
                this.ResizeHeightTo(newSize.Y, 200, Easing.OutQuint);
            }

            protected override FrameworkMenu CreateSubMenu() => new BasicMenu(Direction.Vertical);

            protected override DrawableDropdownMenuItem CreateDrawableDropdownMenuItem(MenuItem item) => new OptionsDropdownMenuItem(item);

            protected override ScrollContainer<Drawable> CreateScrollContainer(Direction direction) => new OsuScrollContainer(direction);

            private partial class OptionsDropdownMenuItem : DrawableDropdownMenuItem
            {
                private OsuSpriteText content = null!;

                public OptionsDropdownMenuItem(MenuItem item)
                    : base(item)
                {
                    Foreground.Padding = new MarginPadding { Horizontal = 12 };
                    Foreground.AutoSizeAxes = Axes.None;
                    Foreground.RelativeSizeAxes = Axes.Both;
                    BackgroundColour = Color4.Transparent;
                    BackgroundColourHover = M.DROPDOWN_HIGHLIGHT;
                    BackgroundColourSelected = Color4.White.Opacity(0.12f);
                }

                public override void SetFlowDirection(Direction direction)
                {
                    // instead of deriving it from the foreground, whose size changes when the selected option turns bold.
                    RelativeSizeAxes = Axes.X;
                    AutoSizeAxes = Axes.None;
                    Height = M.DROPDOWN_OPTION_HEIGHT;
                }

                protected override Drawable CreateContent() => content = new OsuSpriteText
                {
                    Anchor = Anchor.CentreLeft,
                    Origin = Anchor.CentreLeft,
                    Font = M.Font(M.DROPDOWN_OPTION_FONT_SIZE),
                };

                protected override void UpdateForegroundColour()
                {
                    base.UpdateForegroundColour();
                    content.Font = M.Font(M.DROPDOWN_OPTION_FONT_SIZE, IsSelected ? FontWeight.Bold : FontWeight.Regular);
                }
            }
        }
    }
}
