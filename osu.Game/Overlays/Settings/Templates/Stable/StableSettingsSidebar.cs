// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Linq;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Threading;
using M = osu.Game.Overlays.Settings.Templates.Stable.StableOptionsMetrics;

namespace osu.Game.Overlays.Settings.Templates.Stable
{
    /// <summary>
    /// It never has a back button of its own; the root panel shows <see cref="StableBackButton"/> instead.
    /// </summary>
    public partial class StableSettingsSidebar : SettingsSidebar
    {
        public StableSettingsSidebar()
            : base(false, M.SIDEBAR_WIDTH, M.SIDEBAR_EXPANDED_WIDTH)
        {
            Expanded.Value = false;
        }

        protected override bool ExpandOnHover => false;

        /// <summary>
        /// Whether this sidebar currently accepts hover and click input (disabled while a sub-panel is covering the root panel).
        /// </summary>
        public bool Interactive { get; set; } = true;

        public override bool PropagatePositionalInputSubTree => base.PropagatePositionalInputSubTree && Interactive;

        private ScheduledDelegate? pendingChange;
        private bool targetExpanded;

        protected override void LoadComplete()
        {
            base.LoadComplete();

            Expanded.BindValueChanged(e =>
            {
                if (targetExpanded != e.NewValue)
                {
                    pendingChange?.Cancel();
                    pendingChange = null;
                    targetExpanded = e.NewValue;
                }
            });
        }

        protected override void Update()
        {
            base.Update();

            bool hoveringTab = Interactive && FillFlow.Any(tab => tab.IsHovered);

            if (hoveringTab == targetExpanded)
                return;

            // either way the change waits for the mouse to rest for a moment, as expandDelayTabs does.
            targetExpanded = hoveringTab;
            pendingChange?.Cancel();
            pendingChange = Scheduler.AddDelayed(() => Expanded.Value = targetExpanded, M.SIDEBAR_EXPAND_DELAY);
        }

        // the expanded column slides over the options rather than pushing them aside.
        public override float ContentOffset => M.SIDEBAR_WIDTH;

        protected override Drawable CreateBackground(OverlayColourProvider colourProvider) => new Box
        {
            Colour = M.SIDEBAR_BACKGROUND,
            RelativeSizeAxes = Axes.Both,
        };
    }
}
