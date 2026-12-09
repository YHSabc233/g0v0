// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Concurrent;
using System.Globalization;
using osu.Framework.Localisation;

namespace osu.Game.Utils
{
    /// <summary>
    /// The portion of a date/time value which a <see cref="LocalisedDate"/> should display.
    /// </summary>
    public enum DateFormatStyle
    {
        /// <summary>
        /// The locale's short date pattern, e.g. <c>2026/12/6</c> for Chinese and <c>12/6/2026</c> for English.
        /// </summary>
        ShortDate,

        /// <summary>
        /// The locale's long date pattern with the day of the week removed, e.g. <c>2026年12月6日</c> for Chinese
        /// and <c>December 6, 2026</c> for English.
        /// </summary>
        LongDate,

        /// <summary>
        /// The locale's year/month pattern, e.g. <c>2026年12月</c> for Chinese and <c>December 2026</c> for English.
        /// </summary>
        MonthYear,

        /// <summary>
        /// A short time of day honouring the user's 24-hour display preference, e.g. <c>15:04</c> or <c>下午 3:04</c>.
        /// </summary>
        Time,

        /// <summary>
        /// A time of day including seconds, honouring the user's 24-hour display preference.
        /// </summary>
        TimeWithSeconds,

        /// <summary>
        /// <see cref="LongDate"/> followed by <see cref="Time"/>.
        /// </summary>
        DateTime,

        /// <summary>
        /// <see cref="LongDate"/> followed by <see cref="TimeWithSeconds"/>.
        /// </summary>
        DateTimeWithSeconds,

        /// <summary>
        /// <see cref="TimeWithSeconds"/> followed by the UTC offset of the value, e.g. <c>15:04:05 UTC+08:00</c>.
        /// </summary>
        TimeWithOffset,
    }

    /// <summary>
    /// A date/time value which is formatted using the conventions of the locale of the current UI thread.
    /// </summary>
    public class LocalisedDate : ILocalisableStringData
    {
        private static readonly ConcurrentDictionary<(string culture, DateFormatStyle style, bool prefer24Hour), string> pattern_cache
            = new ConcurrentDictionary<(string, DateFormatStyle, bool), string>();

        private readonly DateTimeOffset date;
        private readonly DateFormatStyle style;
        private readonly bool? prefer24Hour;

        public LocalisedDate(DateTimeOffset date, DateFormatStyle style, bool? prefer24Hour = null)
        {
            this.date = date;
            this.style = style;
            this.prefer24Hour = prefer24Hour;
        }

        public LocalisedDate(DateTime date, DateFormatStyle style, bool? prefer24Hour = null)
            : this(new DateTimeOffset(date), style, prefer24Hour)
        {
        }

        public string GetLocalised(LocalisationParameters parameters)
        {
            CultureInfo culture = parameters.Store?.EffectiveCulture ?? CultureInfo.CurrentCulture;

            return date.ToString(getPattern(culture, style, prefer24Hour), culture);
        }

        public bool Equals(ILocalisableStringData? other)
            => other is LocalisedDate otherDate
               && otherDate.style == style
               && otherDate.prefer24Hour == prefer24Hour
               && otherDate.date.EqualsExact(date);

        public override string ToString() => GetLocalised(LocalisationParameters.DEFAULT);

        private static string getPattern(CultureInfo culture, DateFormatStyle style, bool? prefer24Hour)
        {
            bool prefer24 = prefer24Hour ?? !hasDesignator(culture.DateTimeFormat.ShortTimePattern);

            return pattern_cache.GetOrAdd((culture.Name, style, prefer24), _ => buildPattern(culture, style, prefer24));
        }

        private static string buildPattern(CultureInfo culture, DateFormatStyle style, bool prefer24Hour)
        {
            DateTimeFormatInfo format = culture.DateTimeFormat;

            switch (style)
            {
                default:
                case DateFormatStyle.ShortDate:
                    return format.ShortDatePattern;

                case DateFormatStyle.LongDate:
                    return stripWeekday(format.LongDatePattern);

                case DateFormatStyle.MonthYear:
                    return format.YearMonthPattern;

                case DateFormatStyle.Time:
                    return getTimePattern(format, prefer24Hour, withSeconds: false);

                case DateFormatStyle.TimeWithSeconds:
                    return getTimePattern(format, prefer24Hour, withSeconds: true);

                case DateFormatStyle.DateTime:
                    return $@"{stripWeekday(format.LongDatePattern)} {getTimePattern(format, prefer24Hour, withSeconds: false)}";

                case DateFormatStyle.DateTimeWithSeconds:
                    return $@"{stripWeekday(format.LongDatePattern)} {getTimePattern(format, prefer24Hour, withSeconds: true)}";

                case DateFormatStyle.TimeWithOffset:
                    return $@"{getTimePattern(format, prefer24Hour, withSeconds: true)} 'UTC'z";
            }
        }

        /// <summary>
        /// Removes the day of the week from a long date pattern, keeping the rest of the pattern intact.
        /// </summary>
        private static string stripWeekday(string pattern)
        {
            int index = pattern.IndexOf(@"dddd", StringComparison.Ordinal);
            int length = 4;

            if (index < 0)
            {
                index = pattern.IndexOf(@"ddd", StringComparison.Ordinal);
                length = 3;
            }

            if (index < 0)
                return pattern;

            int end = index + length;

            // drop any letters directly attached to the weekday placeholder (e.g. the Thai "ที่" suffix).
            while (end < pattern.Length && !char.IsWhiteSpace(pattern[end]) && pattern[end] != ',')
                end++;

            string result = pattern.Remove(index, end - index);

            while (result.Contains(@"  ", StringComparison.Ordinal))
                result = result.Replace(@"  ", @" ", StringComparison.Ordinal);

            return result.Trim(' ', ',');
        }

        private static string getTimePattern(DateTimeFormatInfo format, bool prefer24Hour, bool withSeconds)
        {
            string[] patterns = format.GetAllDateTimePatterns(withSeconds ? 'T' : 't');

            foreach (string pattern in patterns)
            {
                if (hasDesignator(pattern) != prefer24Hour)
                    return pattern;
            }

            string fallback = patterns.Length > 0 ? patterns[0] : format.ShortTimePattern;

            string converted = prefer24Hour ? removeDesignator(fallback) : to12Hour(fallback, format);

            return withSeconds ? insertSeconds(converted) : converted;
        }

        /// <summary>
        /// Whether the supplied time pattern contains an AM/PM designator.
        /// </summary>
        /// <remarks>
        /// <c>tt</c> is the documented specifier, while a bare <c>a</c> is its deprecated alias and is still emitted by some cultures.
        /// Quoted literals are skipped so that separator text is not mistaken for a designator.
        /// </remarks>
        private static bool hasDesignator(string pattern)
        {
            for (int i = 0; i < pattern.Length; i++)
            {
                char character = pattern[i];

                if (character == '\'')
                {
                    int closing = pattern.IndexOf('\'', i + 1);

                    if (closing < 0)
                        return false;

                    i = closing;
                    continue;
                }

                if (character == 'a')
                    return true;

                if (character == 't' && i + 1 < pattern.Length && pattern[i + 1] == 't')
                    return true;
            }

            return false;
        }

        private static string removeDesignator(string pattern)
        {
            string result = pattern;

            if (result.Contains(@"tt", StringComparison.Ordinal))
                result = result.Replace(@"tt", string.Empty, StringComparison.Ordinal);
            else
                result = result.Replace(@"a", string.Empty, StringComparison.Ordinal);

            while (result.Contains(@"  ", StringComparison.Ordinal))
                result = result.Replace(@"  ", @" ", StringComparison.Ordinal);

            result = result.Trim();

            return result.Replace(@"hh", @"HH", StringComparison.Ordinal).Replace(@"h", @"HH", StringComparison.Ordinal);
        }

        private static string to12Hour(string pattern, DateTimeFormatInfo format)
        {
            string result = pattern.Replace(@"HH", @"h", StringComparison.Ordinal).Replace(@"H", @"h", StringComparison.Ordinal);

            if (hasDesignator(result))
                return result;

            string designator = format.AMDesignator;

            // CJK locales place the designator before the time (e.g. "下午 3:04").
            bool designatorFirst = designator.Length > 0 && designator[0] > 0x2E7F;

            return designatorFirst ? $@"tt {result}" : $@"{result} tt";
        }

        private static string insertSeconds(string pattern)
        {
            int index = pattern.IndexOf(@"mm", StringComparison.Ordinal);

            if (index < 0 || pattern.Contains('s'))
                return pattern;

            char separator = index > 0 && !char.IsWhiteSpace(pattern[index - 1]) && char.IsPunctuation(pattern[index - 1])
                ? pattern[index - 1]
                : ':';

            return pattern.Insert(index + 2, $@"{separator}ss");
        }
    }
}
