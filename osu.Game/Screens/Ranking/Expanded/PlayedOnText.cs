// Copyright (c) ppy Pty Ltd <contact@ppy.sh> & GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE & LICENCE-OSU file in the repository root for full licence text.

using System;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Localisation;
using osu.Game.Configuration;
using osu.Game.Graphics;
using osu.Game.Graphics.Sprites;
using osu.Game.Utils;

namespace osu.Game.Screens.Ranking.Expanded
{
    public partial class PlayedOnText : OsuSpriteText
    {
        private readonly DateTimeOffset time;
        private readonly bool withPrefix;
        private readonly Bindable<bool> prefer24HourTime = new Bindable<bool>();

        public PlayedOnText(DateTimeOffset time, bool withPrefix)
        {
            this.time = time;
            this.withPrefix = withPrefix;

            Anchor = Anchor.BottomCentre;
            Origin = Anchor.BottomCentre;
            Font = OsuFont.GetFont(size: 10, weight: FontWeight.SemiBold);
        }

        [BackgroundDependencyLoader]
        private void load(OsuConfigManager configManager)
        {
            configManager.BindWith(OsuSetting.Prefer24HourTime, prefer24HourTime);
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            prefer24HourTime.BindValueChanged(_ => updateDisplay(), true);
        }

        private void updateDisplay()
        {
            var timeText = new LocalisableString(new LocalisedDate(time.ToLocalTime(), DateFormatStyle.DateTime, prefer24HourTime.Value));

            if (withPrefix)
                Text = LocalisableString.Format("Played on {0}", timeText);
            else
                Text = timeText;
        }
    }
}
