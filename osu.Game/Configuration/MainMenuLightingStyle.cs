// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Localisation;
using osu.Game.Localisation;

namespace osu.Game.Configuration
{
    public enum MainMenuLightingStyle
    {
        [LocalisableDescription(typeof(UserInterfaceStrings), nameof(UserInterfaceStrings.MainMenuLightingStyleStandard))]
        Standard,

        [LocalisableDescription(typeof(UserInterfaceStrings), nameof(UserInterfaceStrings.MainMenuLightingStyleFestive))]
        Festive,
    }
}
