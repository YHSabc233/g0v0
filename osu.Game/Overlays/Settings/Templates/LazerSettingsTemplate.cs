// Copyright (c) ppy Pty Ltd <contact@ppy.sh> & GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE & LICENCE-OSU file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Localisation;
using osu.Game.Graphics;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.Sprites;
using osuTK;
using osuTK.Graphics;

namespace osu.Game.Overlays.Settings.Templates
{
    /// <summary>
    /// Default lazer control templates (<see cref="LazerSettingsItem"/>, <see cref="LazerSettingsNote"/>) and panel/section chrome.
    /// </summary>
    public partial class LazerSettingsTemplate : ISettingsTemplate
    {
        public static readonly LazerSettingsTemplate DEFAULT = new LazerSettingsTemplate();

        public const int SUBSECTION_HEADER_HEIGHT = 43;
        public const int SUBSECTION_HEADER_FONT_SIZE = 20;

        public Drawable? CreateItemTemplate(SettingsItemV2 item) => new LazerSettingsItem(item);

        public Drawable? CreateButtonTemplate(SettingsButtonV2 button) => null;

        public Drawable CreateNoteTemplate(SettingsNote note) => new LazerSettingsNote(note.Current);

        public bool UseStableLayouts => false;

        public Drawable CreateSubsectionHeader(LocalisableString header) => new OsuSpriteText
        {
            Text = header,
            Font = OsuFont.GetFont(size: SUBSECTION_HEADER_FONT_SIZE),
            Margin = new MarginPadding { Vertical = SettingsSubsection.VERTICAL_PADDING, Horizontal = 5 },
            Padding = SettingsPanel.CONTENT_PADDING,
        };

        public ISettingsSectionFrame CreateSectionFrame(LocalisableString header, Drawable content) => new SectionFrame(header, content);

        public Drawable CreatePanelBackground() => new ColourProviderBox(c => c.Background4)
        {
            Anchor = Anchor.TopRight,
            Origin = Anchor.TopRight,
            Scale = new Vector2(2, 1), // over-extend to the left for transitions
            RelativeSizeAxes = Axes.Both,
        };

        public Drawable CreatePanelHeader(LocalisableString title, LocalisableString description) => new SettingsHeader(title, description);

        public Drawable CreatePinnedHeaderBackground() => new ColourProviderBox(c => c.Background5)
        {
            RelativeSizeAxes = Axes.Both,
        };

        public SettingsSearchTextBox CreateSearchTextBox() => new SettingsSearchTextBox();

        public Drawable CreateSearchBar(SettingsSearchTextBox textBox)
        {
            textBox.RelativeSizeAxes = Axes.X;
            textBox.Anchor = Anchor.TopCentre;
            textBox.Origin = Anchor.TopCentre;

            return new Container
            {
                RelativeSizeAxes = Axes.X,
                AutoSizeAxes = Axes.Y,
                Padding = new MarginPadding
                {
                    Vertical = 6,
                    Left = SettingsPanel.CONTENT_PADDING.Left,
                    Right = SettingsPanel.CONTENT_PADDING.Right,
                },
                Anchor = Anchor.TopCentre,
                Origin = Anchor.TopCentre,
                Child = textBox,
            };
        }

        public SettingsSidebar CreateSidebar(bool showBackButton) => new SettingsSidebar(showBackButton);

        // lazer only shows a back button in sub-panels' sidebars.
        public Drawable? CreateRootBackButton(Action action) => null;

        public ISettingsSidebarButton? CreateSidebarButton(SettingsSection section, Action action) => new SidebarIconButton
        {
            Section = section,
            Action = action,
        };

        public ISettingsSidebarButton? SelectSidebarButton(IEnumerable<ISettingsSidebarButton> buttons, SettingsSection? section)
            => buttons.FirstOrDefault(b => b.Section == section);

        internal sealed partial class LazerSettingsItem : CompositeDrawable
        {
            private readonly SettingsItemV2 item;

            private SettingsRevertToDefaultButton revertButton = null!;

            private readonly BindableBool controlDefault = new BindableBool(true);
            private readonly BindableBool controlEnabled = new BindableBool(true);

            public LazerSettingsItem(SettingsItemV2 item)
            {
                this.item = item;

                RelativeSizeAxes = Axes.X;
                AutoSizeAxes = Axes.Y;
            }

            [BackgroundDependencyLoader]
            private void load()
            {
                item.Control.ValueChanged += onSettingChanged;

                InternalChild = new FillFlowContainer
                {
                    RelativeSizeAxes = Axes.X,
                    AutoSizeAxes = Axes.Y,
                    Padding = SettingsPanel.CONTENT_PADDING,
                    Direction = FillDirection.Vertical,
                    Children = new Drawable[]
                    {
                        new Container
                        {
                            RelativeSizeAxes = Axes.X,
                            AutoSizeAxes = Axes.Y,
                            Children = new[]
                            {
                                revertButton = new SettingsRevertToDefaultButton
                                {
                                    Anchor = Anchor.TopRight,
                                    Origin = Anchor.TopRight,
                                    Action = item.ApplyDefault,
                                },
                                new Container
                                {
                                    RelativeSizeAxes = Axes.X,
                                    AutoSizeAxes = Axes.Y,
                                    Child = (Drawable)item.Control,
                                }
                            }
                        },
                        new LazerSettingsNote(item.Note)
                        {
                            RelativeSizeAxes = Axes.X,
                        },
                    },
                };
            }

            protected override void LoadComplete()
            {
                base.LoadComplete();

                controlDefault.Value = item.Control.IsDefault;
                controlEnabled.Value = !item.Control.IsDisabled;

                controlDefault.BindValueChanged(_ => updateDefaultState());
                controlEnabled.BindValueChanged(_ => updateDefaultState(), true);
                FinishTransforms(true);
            }

            private void updateDefaultState()
            {
                bool showRevertButton = !controlDefault.Value && controlEnabled.Value && item.ShowRevertToDefaultButton;

                if (showRevertButton)
                    revertButton.Show();
                else
                    revertButton.Hide();
            }

            protected override void Update()
            {
                base.Update();

                controlDefault.Value = item.Control.IsDefault;
                controlEnabled.Value = !item.Control.IsDisabled;

                revertButton.Height = item.Control.MainDrawHeight;
            }

            private void onSettingChanged() => item.NotifySettingChanged();

            protected override void Dispose(bool isDisposing)
            {
                base.Dispose(isDisposing);
                item.Control.ValueChanged -= onSettingChanged;
            }
        }

        /// <summary>
        /// The default lazer visual template for a <see cref="SettingsNote"/>.
        /// </summary>
        internal sealed partial class LazerSettingsNote : CompositeDrawable
        {
            private readonly IBindable<SettingsNote.Data?> current;

            private Box background = null!;
            private OsuTextFlowContainer text = null!;

            [Resolved]
            private OsuColour colours { get; set; } = null!;

            [Resolved]
            private OverlayColourProvider colourProvider { get; set; } = null!;

            public LazerSettingsNote(IBindable<SettingsNote.Data?> current)
            {
                this.current = current.GetBoundCopy();
                RelativeSizeAxes = Axes.X;
            }

            [BackgroundDependencyLoader]
            private void load()
            {
                AutoSizeDuration = 300;
                AutoSizeEasing = Easing.OutQuint;

                InternalChild = new Container
                {
                    RelativeSizeAxes = Axes.X,
                    AutoSizeAxes = Axes.Y,
                    Padding = new MarginPadding { Top = SettingsSection.ITEM_SPACING_V2 },
                    Child = new Container
                    {
                        RelativeSizeAxes = Axes.X,
                        AutoSizeAxes = Axes.Y,
                        CornerRadius = 5,
                        CornerExponent = 2.5f,
                        Masking = true,
                        Children = new Drawable[]
                        {
                            background = new Box
                            {
                                Colour = Color4.Black,
                                RelativeSizeAxes = Axes.Both,
                            },
                            text = new OsuTextFlowContainer(s => s.Font = OsuFont.Style.Caption1.With(weight: FontWeight.SemiBold))
                            {
                                Padding = new MarginPadding(8),
                                RelativeSizeAxes = Axes.X,
                                AutoSizeAxes = Axes.Y,
                            },
                        }
                    },
                };
            }

            protected override void LoadComplete()
            {
                base.LoadComplete();

                current.BindValueChanged(_ => updateDisplay(), true);
                FinishTransforms(true);
            }

            private void updateDisplay()
            {
                // Explicitly use ClearTransforms to clear any existing auto-size transform before modifying size / flag.
                // TODO: This is dodgy as hell and needs to go.
                ClearTransforms(false, @"baseSize");
                ClearTransforms(false, nameof(Height));

                if (current.Value == null)
                {
                    AutoSizeAxes = Axes.None;
                    this.ResizeHeightTo(0, 300, Easing.OutQuint);
                    this.FadeOut(250, Easing.OutQuint);
                    return;
                }

                AutoSizeAxes = Axes.Y;
                this.FadeIn(250, Easing.OutQuint);

                switch (current.Value.Type)
                {
                    case SettingsNote.Type.Informational:
                        background.Colour = colourProvider.Dark2;
                        text.Colour = colourProvider.Content2;
                        break;

                    case SettingsNote.Type.Warning:
                        background.Colour = colours.Orange1;
                        text.Colour = colourProvider.Background5;
                        break;

                    case SettingsNote.Type.Critical:
                        background.Colour = colours.Red1;
                        text.Colour = colourProvider.Background5;
                        break;
                }

                text.Text = current.Value.Text;
            }

            protected override void Dispose(bool isDisposing)
            {
                base.Dispose(isDisposing);
                current.UnbindAll();
            }
        }

        /// <summary>
        /// A box coloured from the <see cref="OverlayColourProvider"/>.
        /// </summary>
        private partial class ColourProviderBox : Box
        {
            private readonly Func<OverlayColourProvider, Color4> colour;

            public ColourProviderBox(Func<OverlayColourProvider, Color4> colour)
            {
                this.colour = colour;
            }

            [BackgroundDependencyLoader]
            private void load(OverlayColourProvider colourProvider)
            {
                Colour = colour(colourProvider);
            }
        }

        /// <summary>
        /// The lazer section frame: a separator, the UI header, and a dim over sections which are not current.
        /// </summary>
        private partial class SectionFrame : CompositeDrawable, ISettingsSectionFrame
        {
            private const int header_size = 30;
            private const int border_size = 2;
            private const float inactive_alpha = 0.8f;

            private readonly LocalisableString header;
            private readonly Drawable content;

            private Box dim = null!;

            public bool RequiresSelectionForInput => true;

            public SectionFrame(LocalisableString header, Drawable content)
            {
                this.header = header;
                this.content = content;

                RelativeSizeAxes = Axes.X;
                AutoSizeAxes = Axes.Y;

                content.Margin = new MarginPadding { Top = header_size + 6 };
            }

            [BackgroundDependencyLoader]
            private void load(OverlayColourProvider colourProvider)
            {
                InternalChildren = new Drawable[]
                {
                    new Box
                    {
                        Name = "separator",
                        Colour = colourProvider.Background6,
                        RelativeSizeAxes = Axes.X,
                        Height = border_size,
                    },
                    new Container
                    {
                        Padding = new MarginPadding { Top = border_size },
                        RelativeSizeAxes = Axes.X,
                        AutoSizeAxes = Axes.Y,
                        Children = new Drawable[]
                        {
                            new Container
                            {
                                RelativeSizeAxes = Axes.X,
                                AutoSizeAxes = Axes.Y,
                                Padding = new MarginPadding
                                {
                                    Top = 24,
                                    Bottom = 40,
                                },
                                Children = new[]
                                {
                                    new OsuSpriteText
                                    {
                                        Font = OsuFont.UI.With(size: header_size),
                                        Text = header,
                                        Margin = SettingsPanel.CONTENT_PADDING,
                                    },
                                    content
                                }
                            },
                            dim = new Box
                            {
                                RelativeSizeAxes = Axes.Both,
                                Colour = colourProvider.Background5,
                                Alpha = inactive_alpha,
                            },
                        }
                    },
                };
            }

            public void UpdateState(bool isCurrent, bool isHovered)
            {
                float dimFade = 0;

                if (!isCurrent)
                    dimFade = isHovered ? 0.5f : inactive_alpha;

                dim.FadeTo(dimFade, 300, Easing.OutQuint);
            }
        }
    }
}
