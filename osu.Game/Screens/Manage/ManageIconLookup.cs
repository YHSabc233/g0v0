// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Graphics.Sprites;
using osu.Game.Graphics;

namespace osu.Game.Screens.Manage
{
    /// <summary>
    /// Maps the values shown by the manage screen onto the icons used to represent them.
    /// </summary>
    public static class ManageIconLookup
    {
        /// <summary>
        /// The icon shown for an entry which covers more than one ruleset.
        /// </summary>
        public static IconUsage MultipleRulesets => OsuIcon.EllipsisHorizontal;

        public static IconUsage GetRulesetIcon(string shortName)
        {
            switch (shortName)
            {
                case @"osu": return OsuIcon.RulesetOsu;
                case @"taiko": return OsuIcon.RulesetTaiko;
                case @"fruits": return OsuIcon.RulesetCatch;
                case @"mania": return OsuIcon.RulesetMania;
                default: return FontAwesome.Regular.QuestionCircle;
            }
        }

        public static IconUsage GetSettingTypeIcon(ManageSettingType type)
        {
            switch (type)
            {
                case ManageSettingType.Boolean: return FontAwesome.Solid.ToggleOn;
                case ManageSettingType.Number: return FontAwesome.Solid.Hashtag;
                default: return FontAwesome.Solid.Font;
            }
        }
    }
}
