// Copyright (c) ppy Pty Ltd <contact@ppy.sh> & GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE & LICENCE-OSU file in the repository root for full licence text.

using System.ComponentModel;

namespace osu.Game.Skinning
{
    /// <summary>
    /// Represents a particular area or part of a game screen whose layout can be customised using the skin editor.
    /// </summary>
    public enum GlobalSkinnableContainers
    {
        [Description("HUD")]
        MainHUDComponents,

        [Description("Song select")]
        SongSelect,

        [Description("Playfield")]
        Playfield,

        [Description("Results")]
        Results,

        /// <summary>
        /// Results components drawn behind the scrolling <see cref="Results"/> page, which stay in place while it scrolls.
        /// </summary>
        [Description("Results (background)")]
        ResultsBackground,

        /// <summary>
        /// Results components drawn over the scrolling <see cref="Results"/> page, which stay in place while it scrolls.
        /// </summary>
        [Description("Results (foreground)")]
        ResultsForeground,
    }
}
