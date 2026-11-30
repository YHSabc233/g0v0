// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Allocation;
using osu.Framework.Input.Events;
using osu.Game.Graphics.UserInterface;
using osuTK.Graphics;
using M = osu.Game.Overlays.Settings.Templates.Stable.StableOptionsMetrics;

namespace osu.Game.Overlays.Settings.Templates.Stable
{
    /// <summary>
    /// The legacy text box: a translucent box with a thin light border, white while typing in it.
    /// </summary>
    public partial class StableTextField : OsuTextBox
    {
        public StableTextField()
        {
            DrawBorder = false;
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            CornerRadius = 0;
            BorderThickness = M.TEXTBOX_BORDER;
            BorderColour = M.TEXTBOX_BORDER_COLOUR;
            BackgroundUnfocused = M.TEXTBOX_BACKGROUND;
            BackgroundFocused = M.TEXTBOX_BACKGROUND_FOCUSED;
            BackgroundCommit = StableSettingsColours.MAIN;
        }

        protected override float LeftRightPadding => 3;

        protected override void OnFocus(FocusEvent e)
        {
            base.OnFocus(e);
            BorderColour = Color4.White;
        }

        protected override void OnFocusLost(FocusLostEvent e)
        {
            base.OnFocusLost(e);
            BorderColour = M.TEXTBOX_BORDER_COLOUR;
        }
    }
}
