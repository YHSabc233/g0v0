// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.IO;
using osu.Framework.Allocation;
using osu.Framework.Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Localisation;
using osu.Game.Graphics;
using osu.Game.Graphics.UserInterfaceV2;
using osu.Game.Localisation;
using osu.Game.Overlays;
using osuTK;

namespace osu.Game.Screens.Manage
{
    /// <summary>
    /// A directory picker which chooses the installation a pane displays.
    /// </summary>
    public partial class ManageInstancePopover : OsuPopover
    {
        private const float footer_height = 50;

        /// <summary>
        /// Fired with the installation the user settled on. The popover hides itself beforehand.
        /// </summary>
        public event Action<ManageInstance>? InstanceSelected;

        private readonly OsuDirectorySelector selector;
        private readonly ManageRowText errorText;
        private readonly ManageInstanceEnvironment environment;

        [Resolved]
        private OsuColour colours { get; set; } = null!;

        public ManageInstancePopover(string? initialPath)
            : this(initialPath, default)
        {
        }

        public ManageInstancePopover(string? initialPath, in ManageInstanceEnvironment environment)
            : base(false)
        {
            this.environment = environment;
            Child = new Container
            {
                Size = new Vector2(550, 450),
                Children = new Drawable[]
                {
                    new Container
                    {
                        RelativeSizeAxes = Axes.Both,
                        Padding = new MarginPadding { Bottom = footer_height },
                        Child = selector = new OsuDirectorySelector(initialPath)
                        {
                            RelativeSizeAxes = Axes.Both,
                        },
                    },
                    new Container
                    {
                        Name = "Footer",
                        Anchor = Anchor.BottomLeft,
                        Origin = Anchor.BottomLeft,
                        RelativeSizeAxes = Axes.X,
                        Height = footer_height,
                        Padding = new MarginPadding { Horizontal = 10, Vertical = 8 },
                        Child = new GridContainer
                        {
                            RelativeSizeAxes = Axes.Both,
                            ColumnDimensions = new[]
                            {
                                new Dimension(),
                                new Dimension(GridSizeMode.AutoSize),
                            },
                            Content = new[]
                            {
                                new Drawable?[]
                                {
                                    errorText = new ManageRowText { Anchor = Anchor.CentreLeft, Origin = Anchor.CentreLeft, Alpha = 0 },
                                    new RoundedButton
                                    {
                                        Anchor = Anchor.CentreRight,
                                        Origin = Anchor.CentreRight,
                                        Text = ManageScreenStrings.Select,
                                        Size = new Vector2(150, 34),
                                        Action = select,
                                    },
                                },
                            },
                        },
                    },
                },
            };
        }

        [BackgroundDependencyLoader]
        private void load(OverlayColourProvider colourProvider)
        {
            Body.BorderColour = colourProvider.Highlight1;
            Body.BorderThickness = 2;

            selector.CurrentPath.BindValueChanged(_ =>
            {
                clearError();
            }, true);
        }

        private void select()
        {
            string? path = selector.CurrentPath.Value?.FullName;

            if (string.IsNullOrEmpty(path) || !Directory.Exists(path))
            {
                showError(ManageScreenStrings.DirectoryMissing);
                return;
            }

            ManageInstanceKind? kind = ManageInstance.DetectKind(path, environment);

            if (kind == null)
            {
                showError(ManageScreenStrings.DirectoryNotInstallation);
                return;
            }

            ManageInstance? instance = ManageInstance.Create(kind.Value, path, out ManageInstanceValidationError error, environment);

            if (instance == null)
            {
                showError(ManageInstance.DescribeError(error));
                return;
            }

            this.HidePopover();
            InstanceSelected?.Invoke(instance);
        }

        private void showError(LocalisableString message)
        {
            errorText.Text = message;
            errorText.Colour = colours.Red1;
            errorText.Alpha = 1;
        }

        private void clearError()
        {
            errorText.Text = string.Empty;
            errorText.Alpha = 0;
        }
    }
}
