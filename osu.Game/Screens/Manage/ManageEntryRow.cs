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
using osu.Game.Localisation;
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

        /// <summary>
        /// The font size of the main column of a row, which shows what the entry actually is.
        /// </summary>
        public const float PRIMARY_TEXT_SIZE = 16;

        /// <summary>
        /// The font size of the columns describing an entry rather than naming it.
        /// </summary>
        public const float SECONDARY_TEXT_SIZE = 14;

        /// <summary>
        /// The size of the icon which identifies a row.
        /// </summary>
        public const float ICON_SIZE = 18;

        /// <summary>
        /// The size of the per-row action buttons.
        /// </summary>
        public const float BUTTON_SIZE = ROW_HEIGHT - 8;

        /// <summary>
        /// The width reserved for the actions of a row.
        /// </summary>
        /// <remarks>
        /// The space is reserved whether or not a row offers every action, so that the columns of all rows of a list end
        /// at the same position. Rows which cannot offer an action show its button disabled instead of omitting it.
        /// </remarks>
        public const float ACTIONS_WIDTH = BUTTON_SIZE * 2 + button_spacing + actions_padding;

        private const float button_spacing = 2;
        private const float actions_padding = 8;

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

        protected ManageEntryRow(string key, string displayName, string searchText = "", bool selectable = true, bool expandable = false, float height = ROW_HEIGHT)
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
                        Icon = FontAwesome.Solid.ChevronRight,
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
                        Height = height,
                        ColumnDimensions = new[]
                        {
                            new Dimension(GridSizeMode.Absolute, selectable ? select_width : 0),
                            new Dimension(GridSizeMode.Absolute, expandable ? expand_width : 0),
                            new Dimension(),
                            new Dimension(GridSizeMode.Absolute, ACTIONS_WIDTH),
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
                                    Spacing = new Vector2(button_spacing),
                                    Padding = new MarginPadding { Right = actions_padding },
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

                    Schedule(() => expandIcon.RotateTo(Expanded.Value ? 90 : 0, 250, Easing.OutQuint));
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

        public ManageRowText(float size = ManageEntryRow.PRIMARY_TEXT_SIZE, bool bold = false, bool mono = false, bool dim = false, bool fill = true)
        {
            this.dim = dim;

            Font = OsuFont.GetFont(typeface: mono ? Typeface.MapleMono : default, size: size, weight: bold ? FontWeight.SemiBold : FontWeight.Regular);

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
    /// <remarks>
    /// An action which does not apply to an entry is shown disabled rather than left out, so that every row of a list
    /// gives its columns the same amount of room.
    /// </remarks>
    public partial class ManageRowButton : IconButton
    {
        public const float SIZE = ManageEntryRow.BUTTON_SIZE;

        public ManageRowButton(IconUsage icon, LocalisableString tooltip, Action action, bool enabled = true)
        {
            Icon = icon;
            TooltipText = tooltip;

            // setting the action re-enables the button, so the requested state has to be applied afterwards.
            Action = action;
            Enabled.Value = enabled;

            Size = new Vector2(SIZE);
            IconScale = new Vector2(0.7f);

            Anchor = Anchor.Centre;
            Origin = Anchor.Centre;
        }

        /// <summary>
        /// Export button template.
        /// </summary>
        public static ManageRowButton Export(Action action, bool enabled = true)
            => new ManageRowButton(FontAwesome.Solid.FileExport, enabled ? ManageScreenStrings.Export : ManageScreenStrings.ActionUnavailable, action, enabled);

        /// <summary>
        /// Delete button template.
        /// </summary>
        public static ManageRowButton Delete(Action action, bool enabled = true)
            => new ManageRowButton(FontAwesome.Solid.Trash, enabled ? ManageScreenStrings.Delete : ManageScreenStrings.ActionUnavailable, action, enabled);
    }
}
