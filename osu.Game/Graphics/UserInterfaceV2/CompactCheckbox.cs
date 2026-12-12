// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Graphics.UserInterface;
using osu.Framework.Input.Events;
using osu.Game.Overlays;
using osuTK;

namespace osu.Game.Graphics.UserInterfaceV2
{
    /// <summary>
    /// A checkbox with a small indicator and an independently sized click target.
    /// </summary>
    public partial class CompactCheckbox : Checkbox
    {
        protected SpriteIcon Indicator { get; }

        [Resolved]
        private OverlayColourProvider colours { get; set; } = null!;

        public CompactCheckbox()
        {
            Size = new Vector2(28);

            AddInternal(Indicator = new SpriteIcon
            {
                Anchor = Anchor.Centre,
                Origin = Anchor.Centre,
                Size = new Vector2(14),
            });
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            Current.BindValueChanged(_ => Scheduler.AddOnce(updateIndicator), true);
            Current.BindDisabledChanged(_ => Scheduler.AddOnce(updateIndicator));
        }

        protected override bool OnHover(HoverEvent e)
        {
            updateIndicator();
            return base.OnHover(e);
        }

        protected override void OnHoverLost(HoverLostEvent e)
        {
            updateIndicator();
            base.OnHoverLost(e);
        }

        private void updateIndicator()
        {
            Indicator.Icon = Current.Value ? FontAwesome.Regular.CheckSquare : FontAwesome.Regular.Square;
            Indicator.Alpha = Current.Disabled ? 0.4f : 1;
            Indicator.Colour = !Current.Disabled && (IsHovered || Current.Value) ? colours.Highlight1 : colours.Content2;
        }
    }
}
