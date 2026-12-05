// Copyright (c) ppy Pty Ltd <contact@ppy.sh> & GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE & LICENCE-OSU file in the repository root for full licence text.

using osu.Framework.Localisation;
using osu.Game.Localisation;

namespace osu.Game.Skinning
{
    /// <summary>
    /// Represents a particular area or part of a game screen whose layout can be customised using the skin editor.
    /// </summary>
    public enum GlobalSkinnableContainers
    {
        [LocalisableDescription(typeof(SkinEditorStrings), nameof(SkinEditorStrings.MainHUDComponents))]
        MainHUDComponents,

        [LocalisableDescription(typeof(SkinEditorStrings), nameof(SkinEditorStrings.SongSelect))]
        SongSelect,

        [LocalisableDescription(typeof(SkinEditorStrings), nameof(SkinEditorStrings.Playfield))]
        Playfield,

        [LocalisableDescription(typeof(SkinEditorStrings), nameof(SkinEditorStrings.Results))]
        Results,

        /// <summary>
        /// Results components drawn behind the scrolling <see cref="Results"/> page, which stay in place while it scrolls.
        /// </summary>
        [LocalisableDescription(typeof(SkinEditorStrings), nameof(SkinEditorStrings.ResultsBackground))]
        ResultsBackground,

        /// <summary>
        /// Results components drawn over the scrolling <see cref="Results"/> page, which stay in place while it scrolls.
        /// </summary>
        [LocalisableDescription(typeof(SkinEditorStrings), nameof(SkinEditorStrings.ResultsForeground))]
        ResultsForeground,
    }
}
