// Copyright (c) ppy Pty Ltd <contact@ppy.sh> & GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE & LICENCE-OSU file in the repository root for full licence text.

using System;
using System.Globalization;
using Humanizer;

namespace osu.Game.Utils
{
    public static class HumanizerUtils
    {
        private static readonly CultureInfo simplified_chinese = new CultureInfo(@"zh-Hans");
        private static readonly CultureInfo traditional_chinese = new CultureInfo(@"zh-Hant");

        /// <summary>
        /// The <see cref="CultureInfo"/> which should be passed to Humanizer for the language currently being displayed.
        /// </summary>
        public static CultureInfo Culture
        {
            get
            {
                CultureInfo culture = CultureInfo.CurrentCulture;

                if (!culture.TwoLetterISOLanguageName.Equals(@"zh", StringComparison.OrdinalIgnoreCase))
                    return culture;

                return isTraditionalChinese(culture) ? traditional_chinese : simplified_chinese;
            }
        }

        private static bool isTraditionalChinese(CultureInfo culture)
        {
            switch (culture.Name)
            {
                case @"zh-TW":
                case @"zh-HK":
                case @"zh-MO":
                    return true;

                default:
                    return culture.Name.Contains(@"Hant", StringComparison.OrdinalIgnoreCase);
            }
        }

        /// <summary>
        /// Turns the current or provided date into a human readable sentence
        /// </summary>
        /// <param name="input">The date to be humanized</param>
        /// <returns>distance of time in words</returns>
        public static string Humanize(DateTimeOffset input) => humanize(c => input.Humanize(culture: c));

        /// <summary>
        /// Turns the current or provided date into a human readable sentence
        /// </summary>
        /// <param name="input">The date to be humanized</param>
        /// <returns>distance of time in words</returns>
        public static string Humanize(DateTime input) => humanize(c => input.Humanize(culture: c));

        /// <summary>
        /// Turns the current or provided timespan into a human readable sentence
        /// </summary>
        /// <param name="input">The date to be humanized</param>
        /// <param name="precision">The maximum number of time units to return. Defaulted is 1 which means the largest unit is returned</param>
        /// <param name="maxUnit">The maximum unit of time to output. The default value is <see cref="TimeUnit.Week"/>. The time units <see cref="TimeUnit.Month"/> and <see cref="TimeUnit.Year"/> will give approximations for time spans bigger 30 days by calculating with 365.2425 days a year and 30.4369 days a month.</param>
        /// <param name="minUnit">The minimum unit of time to output.</param>
        /// <param name="toWords">Uses words instead of numbers if true. E.g. one day.</param>
        /// <returns>distance of time in words</returns>
        public static string Humanize(TimeSpan input, int precision = 1, TimeUnit maxUnit = TimeUnit.Week, TimeUnit minUnit = TimeUnit.Millisecond, bool toWords = false)
            => humanize(c => input.Humanize(precision: precision, culture: c, maxUnit: maxUnit, minUnit: minUnit, toWords: toWords));

        /// <summary>
        /// Performs a Humanizer lookup with the culture returned by <see cref="Culture"/>,
        /// falling back to English if that culture is reported as unsupported.
        /// </summary>
        private static string humanize(Func<CultureInfo, string> lookup)
        {
            // this works around https://github.com/xamarin/xamarin-android/issues/2012 and https://github.com/Humanizr/Humanizer/issues/690#issuecomment-368536282
            try
            {
                return lookup(Culture);
            }
            catch (ArgumentException)
            {
                return lookup(new CultureInfo(@"en-US"));
            }
        }
    }
}
