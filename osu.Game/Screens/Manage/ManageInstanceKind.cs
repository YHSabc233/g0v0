// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Localisation;
using osu.Game.Localisation;

namespace osu.Game.Screens.Manage
{
    /// <summary>
    /// The kind of installation a side of the manage screen is displaying.
    /// </summary>
    public enum ManageInstanceKind
    {
        /// <summary>
        /// An osu!stable installation, read from its directory layout.
        /// </summary>
        Stable,

        /// <summary>
        /// A g0v0!/lazer installation, read from its realm database.
        /// </summary>
        Lazer,
    }

    /// <summary>
    /// The content categories which the manage screen can display and transfer.
    /// </summary>
    /// <remarks>
    /// The order here is the order of the tabs shown at the top of the screen.
    /// </remarks>
    public enum ManageContentType
    {
        [LocalisableDescription(typeof(ManageScreenStrings), nameof(ManageScreenStrings.TabStatistics))]
        Statistics,

        [LocalisableDescription(typeof(ManageScreenStrings), nameof(ManageScreenStrings.TabBeatmaps))]
        Beatmaps,

        [LocalisableDescription(typeof(ManageScreenStrings), nameof(ManageScreenStrings.TabSkins))]
        Skins,

        [LocalisableDescription(typeof(ManageScreenStrings), nameof(ManageScreenStrings.TabCollections))]
        Collections,

        [LocalisableDescription(typeof(ManageScreenStrings), nameof(ManageScreenStrings.TabReplays))]
        Replays,

        [LocalisableDescription(typeof(ManageScreenStrings), nameof(ManageScreenStrings.TabRulesets))]
        Rulesets,

#if DEBUG
        [LocalisableDescription(typeof(ManageScreenStrings), nameof(ManageScreenStrings.TabSettings))]
        Settings,
#endif
    }
}
