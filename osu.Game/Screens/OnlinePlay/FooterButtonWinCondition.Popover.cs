// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Sprites;
using osu.Game.Graphics.UserInterfaceV2;
using osu.Game.Online.Multiplayer;
using osu.Game.Overlays;
using osu.Game.Screens.Select;
using osuTK;

namespace osu.Game.Screens.OnlinePlay
{
    public partial class FooterButtonWinCondition
    {
        public partial class Popover : OsuPopover
        {
            private FillFlowContainer buttonFlow = null!;
            private readonly FooterButtonWinCondition footerButton;

            public required OverlayColourProvider ColourProvider { get; init; }

            private BindableBool reversedFreestyle { get; } = new BindableBool(true);

            // a copy owned by the popover, so that it is unbound when the popover is disposed rather than
            // leaving a handler on the button for every time the popover was opened.
            // ReSharper disable once PrivateFieldCanBeConvertedToLocalVariable (bindings are only weakly referenced)
            private readonly IBindable<bool> freestyle;

            public Popover(FooterButtonWinCondition footerButton)
            {
                this.footerButton = footerButton;

                freestyle = footerButton.Freestyle.GetBoundCopy();
                freestyle.BindValueChanged(e => reversedFreestyle.Value = !e.NewValue, true);
            }

            [BackgroundDependencyLoader]
            private void load()
            {
                Content.Padding = new MarginPadding(5);

                Child = buttonFlow = new FillFlowContainer
                {
                    AutoSizeAxes = Axes.Both,
                    Direction = FillDirection.Vertical,
                    Spacing = new Vector2(3),
                };

                var conditions = Enum.GetValues<WinCondition>();

                foreach (var condition in conditions)
                {
                    buttonFlow.Add(new FooterPopoverButton
                    {
                        Text = condition.GetLocalisableDescription(),
                        Icon = footerButton.CurrentCondition.Value == condition ? FontAwesome.Solid.Check : new IconUsage(),
                        BackgroundColour = footerButton.CurrentCondition.Value == condition ? ColourProvider.Colour4 : ColourProvider.Background3,
                        TextColour = null,
                        Action = () =>
                        {
                            Scheduler.AddDelayed(Hide, 50);
                            footerButton.CurrentCondition.Value = condition;
                        },
                        Enabled =
                        {
                            BindTarget = condition is WinCondition.Score or WinCondition.Accuracy
                                ? new BindableBool(true)
                                : reversedFreestyle
                        }
                    });
                }
            }
        }
    }
}
