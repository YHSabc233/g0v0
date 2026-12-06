// Copyright (c) ppy Pty Ltd <contact@ppy.sh> & GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE & LICENCE-OSU file in the repository root for full licence text.

using System;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Cursor;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Localisation;
using osu.Game.Configuration;
using osu.Game.Graphics.Sprites;
using osu.Game.Utils;
using osuTK;

namespace osu.Game.Graphics
{
    public partial class DateTooltip : VisibilityContainer, ITooltip<DateTimeOffset>
    {
        private readonly OsuSpriteText dateText, timeText;
        private readonly Box background;

        private Bindable<bool>? prefer24HourTime;

        private DateTimeOffset? displayedDate;

        public DateTooltip()
        {
            AutoSizeAxes = Axes.Both;
            Masking = true;
            CornerRadius = 5;

            Children = new Drawable[]
            {
                background = new Box
                {
                    RelativeSizeAxes = Axes.Both
                },
                new FillFlowContainer
                {
                    AutoSizeAxes = Axes.Both,
                    Direction = FillDirection.Horizontal,
                    Padding = new MarginPadding(10),
                    Children = new Drawable[]
                    {
                        dateText = new OsuSpriteText
                        {
                            Font = OsuFont.GetFont(size: 12, weight: FontWeight.Bold),
                            Anchor = Anchor.BottomLeft,
                            Origin = Anchor.BottomLeft,
                        },
                        timeText = new OsuSpriteText
                        {
                            Font = OsuFont.GetFont(size: 12, weight: FontWeight.Regular),
                            Anchor = Anchor.BottomLeft,
                            Origin = Anchor.BottomLeft,
                        }
                    }
                },
            };
        }

        /// <summary>
        /// Whether the time component should be displayed using 24-hour notation,
        /// or <see langword="null"/> to follow the conventions of the displayed language.
        /// </summary>
        private bool? prefer24Hour => prefer24HourTime?.Value;

        [BackgroundDependencyLoader(true)]
        private void load(OsuColour colours, OsuConfigManager? configManager)
        {
            background.Colour = colours.GreySeaFoamDarker;
            timeText.Colour = colours.BlueLighter;

            // the config manager is not available in every host (eg. the tournament client), so fall back to the locale's own convention.
            if (configManager != null)
            {
                prefer24HourTime = configManager.GetBindable<bool>(OsuSetting.Prefer24HourTime);
                prefer24HourTime.BindValueChanged(_ => updateText(), true);
            }
        }

        protected override void PopIn() => this.FadeIn(200, Easing.OutQuint);
        protected override void PopOut() => this.FadeOut(200, Easing.OutQuint);

        public void SetContent(DateTimeOffset date)
        {
            displayedDate = date.ToLocalTime();
            updateText();
        }

        private void updateText()
        {
            if (displayedDate is not DateTimeOffset localDate)
            {
                dateText.Text = string.Empty;
                timeText.Text = string.Empty;
                return;
            }

            dateText.Text = LocalisableString.Format(@"{0} ", new LocalisedDate(localDate, DateFormatStyle.LongDate));
            timeText.Text = new LocalisableString(new LocalisedDate(localDate, DateFormatStyle.TimeWithOffset, prefer24Hour));
        }

        public void Move(Vector2 pos) => Position = pos;
    }
}
