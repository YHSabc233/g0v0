// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Cursor;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Input.Events;
using osu.Framework.Localisation;
using osu.Game.Graphics;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.Sprites;
using osu.Game.Graphics.UserInterface;
using osu.Game.Graphics.UserInterfaceV2;
using osu.Game.Overlays;
using osuTK;

namespace osu.Game.Screens.Manage
{
    /// <summary>
    /// The base of every row shown by the manage screen's lists: a selectable, optionally expandable line of content
    /// with per-entry actions on the right.
    /// </summary>
    public abstract partial class ManageEntryRow : Container
    {
        public const float ROW_HEIGHT = 38;

        private const float select_width = 28;
        private const float expand_width = 22;

        /// <summary>
        /// The key of the entry this row represents.
        /// </summary>
        public string Key { get; }

        /// <summary>
        /// The text the search of the list matches against.
        /// </summary>
        public string SearchText { get; }

        /// <summary>
        /// The name shown to the user when referring to the entry (in dialogs and notifications).
        /// </summary>
        public string DisplayName { get; }

        public readonly BindableBool Selected = new BindableBool();

        public readonly BindableBool Expanded = new BindableBool();

        /// <summary>
        /// The container per-entry action buttons should be added to.
        /// </summary>
        protected readonly FillFlowContainer Actions;

        private readonly Box background;
        private readonly Container rowContent;
        public bool CanSelect { get; }

        [Resolved]
        private OverlayColourProvider colours { get; set; } = null!;

        protected ManageEntryRow(string key, string displayName, string searchText = "", bool selectable = true, bool expandable = false)
        {
            Key = key;
            DisplayName = displayName;
            SearchText = searchText;
            CanSelect = selectable;

            RelativeSizeAxes = Axes.X;
            AutoSizeAxes = Axes.Y;

            SpriteIcon? expandIcon = null;
            var expansion = new Container
            {
                RelativeSizeAxes = Axes.X,
                AutoSizeAxes = Axes.Y,
                Alpha = 0,
                Padding = new MarginPadding { Left = (selectable ? select_width : 0) + expand_width, Bottom = 6 },
            };

            CompactCheckbox? checkbox = null;

            if (selectable)
            {
                checkbox = new CompactCheckbox
                {
                    RelativeSizeAxes = Axes.Both,
                    Size = Vector2.One,
                    Current = Selected,
                };
            }

            OsuClickableContainer? expandButton = null;

            if (expandable)
            {
                expandButton = new OsuClickableContainer
                {
                    RelativeSizeAxes = Axes.Both,
                    Action = () => Expanded.Value = !Expanded.Value,
                    Child = expandIcon = new SpriteIcon
                    {
                        Anchor = Anchor.Centre,
                        Origin = Anchor.Centre,
                        Size = new Vector2(10),
                        Icon = FontAwesome.Solid.CaretRight,
                    },
                };
            }

            AddInternal(background = new Box
            {
                RelativeSizeAxes = Axes.Both,
                Alpha = 0,
            });

            AddInternal(new FillFlowContainer
            {
                RelativeSizeAxes = Axes.X,
                AutoSizeAxes = Axes.Y,
                Direction = FillDirection.Vertical,
                Children = new Drawable[]
                {
                    new GridContainer
                    {
                        RelativeSizeAxes = Axes.X,
                        // Relative-height cells and hidden controls cannot provide the row's intrinsic height.
                        Height = ROW_HEIGHT,
                        ColumnDimensions = new[]
                        {
                            new Dimension(GridSizeMode.Absolute, selectable ? select_width : 0),
                            new Dimension(GridSizeMode.Absolute, expandable ? expand_width : 0),
                            new Dimension(),
                            new Dimension(GridSizeMode.AutoSize),
                        },
                        Content = new[]
                        {
                            new Drawable?[]
                            {
                                checkbox,
                                expandButton,
                                rowContent = new Container { RelativeSizeAxes = Axes.Both },
                                Actions = new FillFlowContainer
                                {
                                    Anchor = Anchor.CentreRight,
                                    Origin = Anchor.CentreRight,
                                    RelativeSizeAxes = Axes.Y,
                                    AutoSizeAxes = Axes.X,
                                    Direction = FillDirection.Horizontal,
                                    Spacing = new Vector2(2),
                                    Padding = new MarginPadding { Right = 8 },
                                },
                            },
                        },
                    },
                    expansion,
                },
            });

            if (expandIcon != null)
            {
                Expanded.BindValueChanged(_ =>
                {
                    expansion.Alpha = Expanded.Value ? 1 : 0;
                    expansion.Clear();

                    if (Expanded.Value)
                        AddExpansionContent(expansion);

                    expandIcon.Icon = Expanded.Value ? FontAwesome.Solid.CaretDown : FontAwesome.Solid.CaretRight;
                });
            }
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            // the content is built once the row has been fully constructed, so that derived rows can use the entries
            // they were handed in their own constructors.
            rowContent.Add(CreateRowContent());
        }

        protected abstract Drawable CreateRowContent();

        /// <summary>
        /// Adds the content shown when the row is expanded.
        /// </summary>
        protected virtual void AddExpansionContent(Container container)
        {
        }

        /// <summary>
        /// Whether the row is currently ticked, and therefore part of the entries the transfer buttons act on.
        /// </summary>
        public bool IsSelected => CanSelect && Selected.Value;

        protected override void LoadComplete()
        {
            base.LoadComplete();

            background.Colour = colours.Background3;
            Selected.BindValueChanged(_ => updateBackground(), true);
        }

        private void updateBackground() => background.FadeTo(IsHovered ? 0.6f : IsSelected ? 0.4f : 0, 100, Easing.OutQuint);

        protected override bool OnHover(HoverEvent e)
        {
            updateBackground();
            return false;
        }

        protected override void OnHoverLost(HoverLostEvent e)
        {
            updateBackground();
            base.OnHoverLost(e);
        }
    }

    /// <summary>
    /// A single line of text inside a <see cref="ManageEntryRow"/>, truncated when there is not enough room.
    /// </summary>
    public partial class ManageRowText : OsuSpriteText, IHasTooltip
    {
        private readonly bool dim;

        public ManageRowText(float size = 13, bool bold = false, bool dim = false, bool fill = true)
        {
            this.dim = dim;

            Font = OsuFont.GetFont(size: size, weight: bold ? FontWeight.SemiBold : FontWeight.Regular);

            if (fill)
            {
                RelativeSizeAxes = Axes.X;
                ((SpriteText)this).Truncate = true;
            }
        }

        public LocalisableString TooltipText => Text;

        public override bool HandlePositionalInput => IsTruncated;

        [BackgroundDependencyLoader]
        private void load(OverlayColourProvider colours)
        {
            Colour = dim ? colours.Content2 : colours.Content1;
        }
    }

    /// <summary>
    /// An icon button sized for use inside a <see cref="ManageEntryRow"/>.
    /// </summary>
    public partial class ManageRowButton : IconButton
    {
        public const float SIZE = ManageEntryRow.ROW_HEIGHT - 8;

        public ManageRowButton(IconUsage icon, LocalisableString tooltip, Action action)
        {
            Icon = icon;
            TooltipText = tooltip;
            Action = action;
            Size = new Vector2(SIZE);
            IconScale = new Vector2(0.7f);

            Anchor = Anchor.Centre;
            Origin = Anchor.Centre;
        }
    }
}
