// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Cursor;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Graphics.UserInterface;
using osu.Framework.Localisation;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.UserInterface;
using osu.Game.Localisation;
using osu.Game.Overlays;
using osuTK;

namespace osu.Game.Screens.Manage
{
    /// <summary>
    /// The top of a pane: which installation is displayed, and what can be done with it.
    /// </summary>
    public partial class ManagePaneHeader : Container, IHasPopover
    {
        public const float HEIGHT = 44;

        /// <summary>
        /// The installation displayed by the pane this header belongs to.
        /// </summary>
        public readonly Bindable<ManageInstance?> Instance = new Bindable<ManageInstance?>();

        /// <summary>
        /// What the running client knows about itself, so that the picker can tell its own installation apart.
        /// </summary>
        public ManageInstanceEnvironment Environment { get; set; }

        public bool Locked { get; set; }

        public event Action? RefreshRequested;
        public event Action? OpenRequested;
        public event Action? CloseRequested;

        private ManageRowText addressText = null!;
        private IconButton refreshButton = null!;
        private IconButton openButton = null!;
        private IconButton closeButton = null!;

        [BackgroundDependencyLoader]
        private void load(OverlayColourProvider colours)
        {
            RelativeSizeAxes = Axes.X;
            Height = HEIGHT;

            AddRange(new Drawable[]
            {
                new Box
                {
                    RelativeSizeAxes = Axes.Both,
                    Colour = colours.Background4,
                },
                new GridContainer
                {
                    RelativeSizeAxes = Axes.Both,
                    ColumnDimensions = new[]
                    {
                        new Dimension(),
                        new Dimension(GridSizeMode.AutoSize),
                    },
                    Content = new[]
                    {
                        new Drawable[]
                        {
                            new OsuClickableContainer
                            {
                                RelativeSizeAxes = Axes.Both,
                                Action = ShowInstancePicker,
                                TooltipText = ManageScreenStrings.SelectInstance,
                                Child = new Container
                                {
                                    RelativeSizeAxes = Axes.Both,
                                    Children = new Drawable[]
                                    {
                                        new Container
                                        {
                                            RelativeSizeAxes = Axes.Both,
                                            Padding = new MarginPadding { Left = 12, Right = 24 },
                                            Child = addressText = new ManageRowText
                                            {
                                                Anchor = Anchor.CentreLeft,
                                                Origin = Anchor.CentreLeft,
                                            },
                                        },
                                        new SpriteIcon
                                        {
                                            Anchor = Anchor.CentreRight,
                                            Origin = Anchor.CentreRight,
                                            X = -10,
                                            Size = new Vector2(9),
                                            Icon = FontAwesome.Solid.ChevronDown,
                                        },
                                    },
                                },
                            },
                            new FillFlowContainer
                            {
                                Anchor = Anchor.CentreRight,
                                Origin = Anchor.CentreRight,
                                RelativeSizeAxes = Axes.Y,
                                AutoSizeAxes = Axes.X,
                                Direction = FillDirection.Horizontal,
                                Spacing = new Vector2(4),
                                Padding = new MarginPadding { Right = 8 },
                                Children = new Drawable[]
                                {
                                    refreshButton = createButton(FontAwesome.Solid.Sync, ManageScreenStrings.Refresh, () =>
                                    {
                                        if (!Locked)
                                            RefreshRequested?.Invoke();
                                    }),
                                    openButton = createButton(FontAwesome.Solid.Folder, ManageScreenStrings.OpenDirectory, () => OpenRequested?.Invoke()),
                                    closeButton = createButton(FontAwesome.Solid.Times, ManageScreenStrings.Close, () =>
                                    {
                                        if (!Locked)
                                            CloseRequested?.Invoke();
                                    }),
                                },
                            },
                        },
                    },
                },
            });
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            Instance.BindValueChanged(_ => updateState(), true);
        }

        /// <summary>
        /// Shows the installation picker, anchored to the address area of this header.
        /// </summary>
        public void ShowInstancePicker() => this.ShowPopover();

        public Popover? GetPopover()
        {
            if (Locked)
                return null;

            var popover = new ManageInstancePopover(Instance.Value?.Path, Environment);

            popover.InstanceSelected += instance =>
            {
                this.HidePopover();

                if (Locked)
                    instance.Dispose();
                else
                    Instance.Value = instance;
            };

            return popover;
        }

        private IconButton createButton(IconUsage icon, LocalisableString tooltip, Action action)
        {
            return new IconButton
            {
                Anchor = Anchor.Centre,
                Origin = Anchor.Centre,
                Size = new Vector2(ManageEntryRow.BUTTON_SIZE),
                Icon = icon,
                IconScale = new Vector2(0.65f),
                TooltipText = tooltip,
                Action = action,
            };
        }

        private void updateState()
        {
            ManageInstance? instance = Instance.Value;

            if (instance == null)
            {
                addressText.Text = ManageScreenStrings.SelectInstance;
                addressText.Alpha = 0.7f;
            }
            else
            {
                addressText.Text = $@"[{GetKindLabel(instance)}] {instance.Path}";
                addressText.Alpha = 1;
            }

            refreshButton.Alpha = instance != null ? 1 : 0;
            openButton.Alpha = instance != null ? 1 : 0;
            closeButton.Alpha = instance != null ? 1 : 0;
        }

        /// <summary>
        /// The label shown for an installation, which marks the one the running client is using.
        /// </summary>
        public static string GetKindLabel(ManageInstance instance) => (instance.IsRunning
            ? ManageScreenStrings.InstanceRunning(GetKindLabel(instance.Kind))
            : GetKindLabel(instance.Kind)).ToString();

        public static string GetKindLabel(ManageInstanceKind kind) => kind switch
        {
            ManageInstanceKind.Stable => ManageScreenStrings.InstanceStable.ToString(),
            _ => ManageScreenStrings.InstanceLazer.ToString(),
        };
    }
}
