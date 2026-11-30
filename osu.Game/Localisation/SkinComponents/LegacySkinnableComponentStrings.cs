// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Localisation;

namespace osu.Game.Localisation.SkinComponents
{
    public static class LegacySkinnableComponentStrings
    {
        private const string prefix = @"osu.Game.Resources.Localisation.SkinComponents.LegacySkinnableComponent";

        /// <summary>
        /// "Text shadow"
        /// </summary>
        public static LocalisableString TextShadow => new TranslatableString(getKey(@"text_shadow"), @"Text shadow");

        /// <summary>
        /// "Draw a shadow under the text."
        /// </summary>
        public static LocalisableString TextShadowDescription => new TranslatableString(getKey(@"text_shadow_description"), @"Draw a shadow under the text.");

        private static string getKey(string key) => $@"{prefix}:{key}";
    }
}
