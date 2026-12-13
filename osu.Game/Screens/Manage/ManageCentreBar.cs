// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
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
        /// Whether shift is currently held, which turns copying into moving.
        /// </summary>
        public readonly BindableBool ShiftHeld = new BindableBool();

        /// <summary>
        /// Whether both sides are in a state where content can be transferred between them.
        /// </summary>
        public readonly BindableBool CanTransfer = new BindableBool();

        public readonly BindableBool CanSync = new BindableBool();

        public readonly BindableBool CanMove = new BindableBool();

        /// <summary>
        /// Fired with whether every entry of the category should be transferred, rather than only the ticked ones.
        /// </summary>
        public event Action<bool>? TransferRequested;

        public event Action? SyncRequested;

        private readonly Box background;
        private readonly Box separator;
        private readonly IconButton directionButton;
        private readonly IconButton copyAllButton;
        private readonly IconButton copySelectedButton;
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
                                copyAllButton = new IconButton
                                {
                                    Anchor = Anchor.TopCentre,
                                    Origin = Anchor.TopCentre,
                                    Size = new Vector2(ManageEntryRow.BUTTON_SIZE),
                                    IconScale = new Vector2(0.7f),
                                    Action = () => requestTransfer(true),
                                },
                                separator = new Box
                                {
                                    Anchor = Anchor.TopCentre,
                                    Origin = Anchor.TopCentre,
                                    Width = 26,
                                    Height = 1,
                                    Alpha = 0.15f,
                                },
                                copySelectedButton = new IconButton
                                {
                                    Anchor = Anchor.TopCentre,
                                    Origin = Anchor.TopCentre,
                                    Size = new Vector2(ManageEntryRow.BUTTON_SIZE),
                                    IconScale = new Vector2(0.7f),
                                    Action = () => requestTransfer(false),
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
        private void load(OverlayColourProvider colours)
        {
            background.Colour = colours.Background3;
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            ShiftHeld.BindValueChanged(_ => updateButtons(), true);
            RightToLeft.BindValueChanged(_ => updateButtons());
            CanTransfer.BindValueChanged(_ => updateButtons());
            CanSync.BindValueChanged(_ => updateButtons());
            CanMove.BindValueChanged(_ => updateButtons());
        }

        protected override void Update()
        {
            base.Update();

            bool shift = CanMove.Value && GetContainingInputManager()?.CurrentState.Keyboard.ShiftPressed == true;

            if (ShiftHeld.Value != shift)
                ShiftHeld.Value = shift;
        }

        private void requestTransfer(bool all)
        {
            if (CanTransfer.Value)
                TransferRequested?.Invoke(all);
        }

        private void updateButtons()
        {
            if (!IsLoaded)
                return;

            bool shift = ShiftHeld.Value;

            copyAllButton.Icon = shift ? FontAwesome.Solid.LayerGroup : FontAwesome.Solid.Copy;
            copyAllButton.TooltipText = shift ? ManageScreenStrings.MoveAll : ManageScreenStrings.CopyAllTooltip;

            copySelectedButton.Icon = shift ? FontAwesome.Solid.Share : FontAwesome.Regular.Copy;
            copySelectedButton.TooltipText = shift ? ManageScreenStrings.Move : ManageScreenStrings.CopyTooltip;

            directionButton.Icon = RightToLeft.Value ? FontAwesome.Solid.ArrowLeft : FontAwesome.Solid.ArrowRight;

            copyAllButton.FadeTo(CanTransfer.Value ? 1 : 0.3f, 150, Easing.OutQuint);
            copySelectedButton.FadeTo(CanTransfer.Value ? 1 : 0.3f, 150, Easing.OutQuint);
            syncButton.FadeTo(CanSync.Value ? 1 : 0.3f, 150, Easing.OutQuint);
        }
    }
}
