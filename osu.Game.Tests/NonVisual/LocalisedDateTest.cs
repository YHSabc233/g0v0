// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Globalization;
using NUnit.Framework;
using osu.Game.Utils;

namespace osu.Game.Tests.NonVisual
{
    [TestFixture]
    public class LocalisedDateTest
    {
        private static readonly DateTimeOffset sample = new DateTimeOffset(2026, 12, 6, 15, 4, 5, TimeSpan.FromHours(8));

        [TestCase("en", @"December 6, 2026")]
        [TestCase("zh", @"2026年12月6日")]
        [TestCase("zh-TW", @"2026年12月6日")]
        [TestCase("ja", @"2026年12月6日")]
        [TestCase("ko", @"2026년 12월 6일")]
        [TestCase("de", @"6. Dezember 2026")]
        [TestCase("fr", @"6 décembre 2026")]
        public void TestLongDate(string cultureName, string expected)
            => runWithCulture(cultureName, () => Assert.That(format(sample, DateFormatStyle.LongDate), Is.EqualTo(expected)));

        [Test]
        public void TestLongDateDoesNotIncludeWeekday()
        {
            // the long date pattern of most cultures starts with (or ends in) the day of the week, which is not wanted here.
            foreach (string cultureName in new[] { "en", "zh", "zh-TW", "ja", "ko", "de", "ru", "th" })
            {
                runWithCulture(cultureName, () =>
                {
                    string formatted = new LocalisedDate(sample, DateFormatStyle.LongDate).ToString();
                    string weekday = sample.ToString("dddd", CultureInfo.CurrentCulture);

                    Assert.That(formatted, Does.Not.Contain(weekday), $"{cultureName} should not contain the day of the week");
                });
            }
        }

        [Test]
        public void TestMonthYear()
        {
            runWithCulture("en", () => Assert.That(format(sample, DateFormatStyle.MonthYear), Is.EqualTo(@"December 2026")));
            runWithCulture("zh", () => Assert.That(format(sample, DateFormatStyle.MonthYear), Is.EqualTo(@"2026年12月")));
        }

        [TestCase("en", true, @"December 6, 2026 15:04")]
        [TestCase("en", false, @"December 6, 2026 3:04 PM")]
        [TestCase("zh", true, @"2026年12月6日 15:04")]
        [TestCase("zh", false, @"2026年12月6日 下午 3:04")]
        [TestCase("ja", true, @"2026年12月6日 15:04")]
        public void TestDateTime(string cultureName, bool prefer24Hour, string expected)
            => runWithCulture(cultureName, () => Assert.That(format(sample, DateFormatStyle.DateTime, prefer24Hour), Is.EqualTo(expected)));

        [TestCase("en", true, @"15:04:05")]
        [TestCase("en", false, @"3:04:05 PM")]
        [TestCase("zh", true, @"15:04:05")]
        [TestCase("da", true, @"15.04.05")]
        public void TestTimeWithSeconds(string cultureName, bool prefer24Hour, string expected)
            => runWithCulture(cultureName, () => Assert.That(format(sample, DateFormatStyle.TimeWithSeconds, prefer24Hour), Is.EqualTo(expected)));

        [Test]
        public void TestPrefer24HourIsIgnoredWhenCultureHasNo24HourPattern()
        {
            // Danish always uses a period as the time separator, and this should be respected regardless of preference.
            runWithCulture("da", () =>
            {
                Assert.That(format(sample, DateFormatStyle.Time, false), Is.EqualTo(@"3.04 PM"));
                Assert.That(format(sample, DateFormatStyle.Time, true), Is.EqualTo(@"15.04"));
            });
        }

        [Test]
        public void TestEquality()
        {
            var a = new LocalisedDate(sample, DateFormatStyle.DateTime, true);

            Assert.That(a.Equals(new LocalisedDate(sample, DateFormatStyle.DateTime, true)), Is.True);
            Assert.That(a.Equals(new LocalisedDate(sample, DateFormatStyle.DateTime, false)), Is.False);
            Assert.That(a.Equals(new LocalisedDate(sample.AddSeconds(1), DateFormatStyle.DateTime, true)), Is.False);
            Assert.That(a.Equals(new LocalisedDate(sample, DateFormatStyle.LongDate, true)), Is.False);
        }

        [Test]
        public void TestEveryCultureFormats()
        {
            // patterns are derived by editing the culture's own ones, which must never produce an invalid format string.
            var failures = new System.Collections.Generic.List<string>();

            foreach (var culture in CultureInfo.GetCultures(CultureTypes.AllCultures))
            {
                runWithCulture(culture.Name, () =>
                {
                    foreach (DateFormatStyle style in Enum.GetValues<DateFormatStyle>())
                    {
                        foreach (bool? prefer24Hour in new bool?[] { null, true, false })
                        {
                            try
                            {
                                _ = new LocalisedDate(sample, style, prefer24Hour).ToString();
                            }
                            catch (Exception e)
                            {
                                failures.Add($"{culture.Name} {style} {prefer24Hour}: {e.GetType().Name}");
                            }
                        }
                    }
                });
            }

            Assert.That(failures, Is.Empty);
        }

        /// <summary>
        /// Formats a date, treating the non-breaking spaces newer ICU versions put in some patterns (e.g. before "PM") as regular spaces.
        /// </summary>
        private static string format(DateTimeOffset date, DateFormatStyle style, bool? prefer24Hour = null)
            => new LocalisedDate(date, style, prefer24Hour).ToString().Replace('\u202F', ' ').Replace('\u00A0', ' ');

        private static void runWithCulture(string cultureName, Action action)
        {
            CultureInfo originalCulture = CultureInfo.CurrentCulture;
            CultureInfo originalUiCulture = CultureInfo.CurrentUICulture;

            try
            {
                CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo(cultureName);
                action();
            }
            finally
            {
                CultureInfo.CurrentCulture = originalCulture;
                CultureInfo.CurrentUICulture = originalUiCulture;
            }
        }
    }
}
