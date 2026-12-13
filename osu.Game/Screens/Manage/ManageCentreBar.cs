// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Game.Graphics;
using osu.Game.Graphics.UserInterface;
using osu.Game.Localisation;
using osu.Game.Overlays;
using osuTK;

namespace osu.Game.Screens.Manage
{
    /// <summary>
    /// The vertical strip between the two panes, holding the buttons which move content from one side to the other.
    /// </summary>
    public partial class ManageCentreBar : Container
    {
        public const float WIDTH = 50;

        /// <summary>
        /// Whether the buttons act on the right pane instead of the left one.
        /// </summary>
        public readonly BindableBool RightToLeft = new BindableBool();

        /// <summary>
        /// Whether both sides are in a state where content can be transferred between them.
        /// </summary>
        public readonly BindableBool CanTransfer = new BindableBool();

        public readonly BindableBool CanSync = new BindableBool();

        public readonly BindableBool CanMove = new BindableBool();
        public readonly BindableInt SelectedCount = new BindableInt();
        public readonly BindableInt DeletableCount = new BindableInt();

        public event Action<ManageTransferMode>? TransferRequested;
        public event Action? DeleteRequested;

        public event Action? SyncRequested;

        private readonly Box background;
        private readonly Box separator;
        private readonly IconButton directionButton;
        private readonly IconButton copySelectedButton;
        private readonly IconButton moveSelectedButton;
        private readonly IconButton deleteSelectedButton;
        private readonly IconButton syncButton;

        public ManageCentreBar()
        {
            RelativeSizeAxes = Axes.Y;
            Width = WIDTH;

            AddInternal(background = new Box
            {
                RelativeSizeAxes = Axes.Both,
            });

            AddInternal(new GridContainer
            {
                RelativeSizeAxes = Axes.Both,
                RowDimensions = new[]
                {
                    new Dimension(GridSizeMode.Absolute, 46),
                    new Dimension(),
                    new Dimension(GridSizeMode.Absolute, 46),
                },
                Content = new[]
                {
                    new Drawable?[]
                    {
                        new Container
                        {
                            RelativeSizeAxes = Axes.Both,
                            Child = directionButton = new IconButton
                            {
                                Anchor = Anchor.Centre,
                                Origin = Anchor.Centre,
                                Size = new Vector2(ManageEntryRow.BUTTON_SIZE),
                                IconScale = new Vector2(0.6f),
                                Action = () => RightToLeft.Value = !RightToLeft.Value,
                            },
                        },
                    },
                    new Drawable?[]
                    {
                        new FillFlowContainer
                        {
                            Anchor = Anchor.Centre,
                            Origin = Anchor.Centre,
                            AutoSizeAxes = Axes.Both,
                            Direction = FillDirection.Vertical,
                            Spacing = new Vector2(0, 10),
                            Children = new Drawable[]
                            {
                                copySelectedButton = new IconButton
                                {
                                    Anchor = Anchor.TopCentre,
                                    Origin = Anchor.TopCentre,
                                    Size = new Vector2(ManageEntryRow.BUTTON_SIZE),
                                    IconScale = new Vector2(0.7f),
                                    Icon = FontAwesome.Regular.Copy,
                                    Action = () => TransferRequested?.Invoke(ManageTransferMode.Copy),
                                },
                                moveSelectedButton = new IconButton
                                {
                                    Anchor = Anchor.TopCentre,
                                    Origin = Anchor.TopCentre,
                                    Size = new Vector2(ManageEntryRow.BUTTON_SIZE),
                                    IconScale = new Vector2(0.7f),
                                    Icon = FontAwesome.Solid.Share,
                                    Action = () => TransferRequested?.Invoke(ManageTransferMode.Move),
                                },
                                separator = new Box
                                {
                                    Anchor = Anchor.TopCentre,
                                    Origin = Anchor.TopCentre,
                                    Width = 26,
                                    Height = 1,
                                    Alpha = 0.15f,
                                },
                                deleteSelectedButton = new IconButton
                                {
                                    Anchor = Anchor.TopCentre,
                                    Origin = Anchor.TopCentre,
                                    Size = new Vector2(ManageEntryRow.BUTTON_SIZE),
                                    IconScale = new Vector2(0.7f),
                                    Icon = FontAwesome.Solid.Trash,
                                    Action = () => DeleteRequested?.Invoke(),
                                },
                                syncButton = new IconButton
                                {
                                    Anchor = Anchor.TopCentre,
                                    Origin = Anchor.TopCentre,
                                    Size = new Vector2(ManageEntryRow.BUTTON_SIZE),
                                    IconScale = new Vector2(0.7f),
                                    Icon = FontAwesome.Solid.Sync,
                                    TooltipText = ManageScreenStrings.SyncTooltip,
                                    Action = () =>
                                    {
                                        if (CanSync.Value)
                                            SyncRequested?.Invoke();
                                    },
                                },
                            },
                        },
                    },
                    new Drawable?[] { new Container() },
                },
            });

            separator.Colour = Colour4.White;
        }

        [BackgroundDependencyLoader]
        private void load(OverlayColourProvider colours, OsuColour osuColours)
        {
            background.Colour = colours.Background3;
            deleteSelectedButton.IconColour = osuColours.Red;
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            RightToLeft.BindValueChanged(_ => updateButtons(), true);
            CanTransfer.BindValueChanged(_ => updateButtons());
            CanSync.BindValueChanged(_ => updateButtons());
            CanMove.BindValueChanged(_ => updateButtons());
            SelectedCount.BindValueChanged(_ => updateButtons());
            DeletableCount.BindValueChanged(_ => updateButtons());
        }

        private void updateButtons()
        {
            if (!IsLoaded)
                return;

            directionButton.Icon = RightToLeft.Value ? FontAwesome.Solid.ArrowLeft : FontAwesome.Solid.ArrowRight;
            directionButton.TooltipText = ManageScreenStrings.ReverseDirection;
            copySelectedButton.TooltipText = ManageScreenStrings.CopySelected(SelectedCount.Value);
            moveSelectedButton.TooltipText = ManageScreenStrings.MoveSelected(SelectedCount.Value);
            deleteSelectedButton.TooltipText = ManageScreenStrings.DeleteSelected(DeletableCount.Value);

            setEnabled(copySelectedButton, CanTransfer.Value && SelectedCount.Value > 0);
            setEnabled(moveSelectedButton, CanMove.Value && SelectedCount.Value > 0);
            setEnabled(deleteSelectedButton, DeletableCount.Value > 0);
            setEnabled(syncButton, CanSync.Value);
        }

        private static void setEnabled(IconButton button, bool enabled)
        {
            button.Enabled.Value = enabled;
            button.FadeTo(enabled ? 1 : 0.3f, 150, Easing.OutQuint);
        }
    }
}
