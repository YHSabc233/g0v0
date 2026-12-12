// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.UserInterface;
using osu.Game.Graphics.UserInterfaceV2;
using osu.Game.Localisation;
using osu.Game.Overlays;
using osuTK;

namespace osu.Game.Screens.Manage
{
    /// <summary>
    /// The difference preview shown before the two sides are brought in line.
    /// </summary>
    public partial class ManageSyncOverlay : OverlayContainer
    {
        /// <summary>
        /// Fired with the differences the user confirmed.
        /// </summary>
        public event Action<IReadOnlyList<ManageSyncSelection>>? ApplyRequested;

        private readonly Box dim;
        private readonly RoundedButton applyButton;
        private readonly Box panelBackground;
        private readonly ManageSyncColumn leftColumn;
        private readonly ManageSyncColumn rightColumn;

        public ManageSyncOverlay()
        {
            RelativeSizeAxes = Axes.Both;

            AddInternal(dim = new Box
            {
                RelativeSizeAxes = Axes.Both,
                Alpha = 0.9f,
            });

            AddInternal(new Container
            {
                Anchor = Anchor.Centre,
                Origin = Anchor.Centre,
                Width = 920,
                RelativeSizeAxes = Axes.Y,
                Height = 0.8f,
                Masking = true,
                CornerRadius = 8,
                Children = new Drawable[]
                {
                    panelBackground = new Box { RelativeSizeAxes = Axes.Both },
                    new GridContainer
                    {
                        RelativeSizeAxes = Axes.Both,
                        Padding = new MarginPadding(20),
                        RowDimensions = new[]
                        {
                            new Dimension(GridSizeMode.AutoSize),
                            new Dimension(GridSizeMode.AutoSize),
                            new Dimension(),
                            new Dimension(GridSizeMode.AutoSize),
                        },
                        Content = new[]
                        {
                            new Drawable?[]
                            {
                                new ManageRowText(18, bold: true, fill: false)
                                {
                                    Anchor = Anchor.TopLeft,
                                    Origin = Anchor.TopLeft,
                                    Text = ManageScreenStrings.SyncHeader,
                                },
                            },
                            new Drawable?[]
                            {
                                new ManageRowText(12, dim: true)
                                {
                                    Padding = new MarginPadding { Top = 4, Bottom = 14 },
                                    Text = ManageScreenStrings.SyncDescription,
                                },
                            },
                            new Drawable?[]
                            {
                                new GridContainer
                                {
                                    RelativeSizeAxes = Axes.Both,
                                    ColumnDimensions = new[]
                                    {
                                        new Dimension(),
                                        new Dimension(GridSizeMode.Absolute, 12),
                                        new Dimension(),
                                    },
                                    Content = new[]
                                    {
                                        new Drawable?[]
                                        {
                                            leftColumn = new ManageSyncColumn(ManagePaneHeader.GetKindLabel(ManageInstanceKind.Lazer)),
                                            new Container(),
                                            rightColumn = new ManageSyncColumn(ManagePaneHeader.GetKindLabel(ManageInstanceKind.Stable)),
                                        },
                                    },
                                },
                            },
                            new Drawable?[]
                            {
                                new FillFlowContainer
                                {
                                    Anchor = Anchor.BottomRight,
                                    Origin = Anchor.BottomRight,
                                    AutoSizeAxes = Axes.Both,
                                    Direction = FillDirection.Horizontal,
                                    Spacing = new Vector2(8),
                                    Padding = new MarginPadding { Top = 14 },
                                    Children = new Drawable[]
                                    {
                                        new RoundedButton
                                        {
                                            Text = ManageScreenStrings.Cancel,
                                            Size = new Vector2(120, 36),
                                            Action = Hide,
                                        },
                                         applyButton = new RoundedButton
                                         {
                                             Text = ManageScreenStrings.Apply,
                                            Size = new Vector2(140, 36),
                                            Action = apply,
                                        },
                                    },
                                },
                            },
                        },
                    },
                },
            });

            leftColumn.SelectionChanged += updateApplyState;
            rightColumn.SelectionChanged += updateApplyState;
        }

        [BackgroundDependencyLoader]
        private void load(OverlayColourProvider colours)
        {
            dim.Colour = colours.Background6;
            panelBackground.Colour = colours.Background5;
        }

        /// <summary>
        /// Fills the preview and shows it.
        /// </summary>
        /// <param name="leftSide">The name of the side the left column belongs to.</param>
        /// <param name="rightSide">The name of the side the right column belongs to.</param>
        /// <param name="onlyInLeft">The entries which only exist in the left pane.</param>
        /// <param name="onlyInRight">The entries which only exist in the right pane.</param>
        public void Present(string leftSide, string rightSide, IReadOnlyList<ManageSyncItem> onlyInLeft, IReadOnlyList<ManageSyncItem> onlyInRight)
        {
            leftColumn.SetSide(leftSide, onlyInLeft);
            rightColumn.SetSide(rightSide, onlyInRight);
            updateApplyState();

            Show();
        }

        private void updateApplyState() => applyButton.Enabled.Value = leftColumn.HasSelection || rightColumn.HasSelection;

        private void apply()
        {
            var selections = new List<ManageSyncSelection>();

            selections.AddRange(leftColumn.GetSelection(fromLeft: true));
            selections.AddRange(rightColumn.GetSelection(fromLeft: false));

            Hide();
            ApplyRequested?.Invoke(selections);
        }

        protected override void PopIn() => this.FadeIn(150, Easing.OutQuint);

        protected override void PopOut() => this.FadeOut(150, Easing.OutQuint);

        protected override bool BlockNonPositionalInput => State.Value == Visibility.Visible;

        /// <summary>
        /// One of the two difference lists.
        /// </summary>
        private partial class ManageSyncColumn : Container
        {
            private readonly ManageRowText label;
            private readonly ManageRowText emptyText;
            private readonly FillFlowContainer flow;
            private readonly List<ManageSyncRow> rows = new List<ManageSyncRow>();

            public event Action? SelectionChanged;

            public bool HasSelection => rows.Any(row => row.Selected.Value);

            public ManageSyncColumn(string side)
            {
                RelativeSizeAxes = Axes.Both;
                Padding = new MarginPadding { Bottom = 4 };

                AddInternal(new GridContainer
                {
                    RelativeSizeAxes = Axes.Both,
                    RowDimensions = new[]
                    {
                        new Dimension(GridSizeMode.Absolute, 32),
                        new Dimension(),
                    },
                    Content = new[]
                    {
                        new Drawable?[]
                        {
                            new GridContainer
                            {
                                RelativeSizeAxes = Axes.X,
                                AutoSizeAxes = Axes.Y,
                                ColumnDimensions = new[]
                                {
                                    new Dimension(),
                                    new Dimension(GridSizeMode.AutoSize),
                                },
                                Content = new[]
                                {
                                    new Drawable?[]
                                    {
                                        label = new ManageRowText(12, bold: true)
                                        {
                                            Anchor = Anchor.CentreLeft,
                                            Origin = Anchor.CentreLeft,
                                            Text = ManageScreenStrings.SyncOnlyIn(side),
                                        },
                                        new IconButton
                                        {
                                            Anchor = Anchor.CentreRight,
                                            Origin = Anchor.CentreRight,
                                            Size = new Vector2(26),
                                            IconScale = new Vector2(0.7f),
                                            Icon = FontAwesome.Regular.CheckSquare,
                                            TooltipText = ManageScreenStrings.SelectAll,
                                            Action = toggleAll,
                                        },
                                    },
                                },
                            },
                        },
                        new Drawable?[]
                        {
                            new Container
                            {
                                RelativeSizeAxes = Axes.Both,
                                Children = new Drawable[]
                                {
                                    new OsuScrollContainer
                                    {
                                        RelativeSizeAxes = Axes.Both,
                                        Child = flow = new FillFlowContainer
                                        {
                                            RelativeSizeAxes = Axes.X,
                                            AutoSizeAxes = Axes.Y,
                                            Direction = FillDirection.Vertical,
                                        },
                                    },
                                    emptyText = new ManageRowText(12, dim: true)
                                    {
                                        Anchor = Anchor.Centre,
                                        Origin = Anchor.Centre,
                                        Alpha = 0,
                                    },
                                },
                            },
                        },
                    },
                });
            }

            public void SetSide(string side, IReadOnlyList<ManageSyncItem> items)
            {
                label.Text = ManageScreenStrings.SyncOnlyIn(side);

                rows.Clear();
                flow.Clear();

                foreach (ManageSyncItem item in items)
                {
                    var row = new ManageSyncRow(item);

                    rows.Add(row);
                    row.Selected.BindValueChanged(_ => SelectionChanged?.Invoke());
                    flow.Add(row);
                }

                emptyText.Alpha = items.Count == 0 ? 1 : 0;
                emptyText.Text = ManageScreenStrings.NoContent(side);
            }

            public IEnumerable<ManageSyncSelection> GetSelection(bool fromLeft) => rows
                                                                               .Where(r => r.Selected.Value)
                                                                               .Select(r => new ManageSyncSelection
                                                                               {
                                                                                   Key = r.Item.Key,
                                                                                   FromLeft = fromLeft,
                                                                               });

            private void toggleAll()
            {
                bool select = rows.Any(r => !r.Selected.Value);

                foreach (ManageSyncRow row in rows)
                    row.Selected.Value = select;
            }
        }

        /// <summary>
        /// A single difference, ticked by default.
        /// </summary>
        private partial class ManageSyncRow : OsuClickableContainer
        {
            public readonly ManageSyncItem Item;
            public readonly BindableBool Selected = new BindableBool(true);

            private readonly SpriteIcon icon;

            [Resolved]
            private OverlayColourProvider colours { get; set; } = null!;

            public ManageSyncRow(ManageSyncItem item)
            {
                Item = item;

                RelativeSizeAxes = Axes.X;
                Height = 30;

                Child = new GridContainer
                {
                    RelativeSizeAxes = Axes.Both,
                    ColumnDimensions = new[]
                    {
                        new Dimension(GridSizeMode.Absolute, 28),
                        new Dimension(),
                    },
                    Content = new[]
                    {
                        new Drawable?[]
                        {
                            new Container
                            {
                                RelativeSizeAxes = Axes.Both,
                                Child = icon = new SpriteIcon
                                {
                                    Anchor = Anchor.Centre,
                                    Origin = Anchor.Centre,
                                    Size = new Vector2(13),
                                },
                            },
                            new Container
                            {
                                RelativeSizeAxes = Axes.Both,
                                Child = new ManageRowText(12) { Anchor = Anchor.CentreLeft, Origin = Anchor.CentreLeft, Text = item.Name },
                            },
                        },
                    },
                };

                Action = () => Selected.Value = !Selected.Value;
            }

            protected override void LoadComplete()
            {
                base.LoadComplete();

                Selected.BindValueChanged(selected => icon.Icon = selected.NewValue ? FontAwesome.Regular.CheckSquare : FontAwesome.Regular.Square, true);
                icon.Colour = colours.Content2;
            }
        }
    }
}
