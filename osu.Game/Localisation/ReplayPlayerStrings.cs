// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Localisation;

namespace osu.Game.Localisation
{
    public static class ReplayPlayerStrings
    {
        private const string prefix = @"osu.Game.Resources.Localisation.ReplayPlayer";

        /// <summary>
        /// "Watching "
        /// </summary>
        public static LocalisableString WatchingPrefix => new TranslatableString(getKey(@"watching_prefix"), @"Watching ");

        /// <summary>
        /// " play "
        /// </summary>
        public static LocalisableString WatchingPlay => new TranslatableString(getKey(@"watching_play"), @" play ");

        /// <summary>
        /// " on "
        /// </summary>
        public static LocalisableString WatchingOn => new TranslatableString(getKey(@"watching_on"), @" on ");

        private static string getKey(string key) => $@"{prefix}:{key}";
    }
}
