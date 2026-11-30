// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Graphics.Sprites;
using osu.Game.Graphics;
using osuTK.Graphics;

namespace osu.Game.Overlays.Settings.Templates.Stable
{
    public static class StableOptionsMetrics
    {
        public const float U = 1.6f;

        public static float Text(float stableTextSize) => stableTextSize * 4 / 3;

        public static FontUsage Font(float size, FontWeight weight = FontWeight.Regular) => OsuFont.GetFont(Typeface.Inter, size: size, weight: weight);

        // ---- panel chrome (Options) ----

        public static readonly Color4 PANEL_BACKGROUND = new Color4(8, 8, 8, 179);

        public const float HEADER_HEIGHT = 100 * U;

        public const float HEADER_TITLE_Y = 40 * U;

        public const float HEADER_SUBTITLE_Y = 60 * U;

        public static readonly Color4 PINNED_HEADER_BACKGROUND = new Color4(8, 8, 8, 128);

        public static readonly float SEARCH_FONT_SIZE = Text(18);

        public static readonly float SEARCH_ICON_SIZE = Text(20) * 0.75f;

        public const float SEARCH_BAR_HEIGHT = 30 * U;

        public const float SIDEBAR_WIDTH = 40 * U;

        public const float SIDEBAR_EXPANDED_WIDTH = 140 * U;

        public const double SIDEBAR_EXPAND_DELAY = 300;

        public const float TAB_HEIGHT = 40 * U;

        public const float TAB_ICON_SIZE = 18 * U;

        public const float TAB_LABEL_X = 45 * U;

        public static readonly float TAB_LABEL_FONT_SIZE = Text(14);

        public static readonly Color4 SIDEBAR_BACKGROUND = new Color4(8, 8, 8, 255);

        public static readonly Color4 TAB_ACTIVE_BACKGROUND = new Color4(8, 8, 8, 191);

        public static readonly Color4 TAB_ICON_COLOUR = new Color4(153, 153, 153, 255);

        public const float TAB_LIGHT_WIDTH = 4 * U;

        // ---- key bindings ----

        // (label on the left, the bound keys as dropdown boxes on the right), so it matches the rest of the options.

        public const float BINDING_KEY_MIN_WIDTH = 40 * U;

        /// <summary>
        /// The key name's inset inside its box.
        /// </summary>
        public const float BINDING_KEY_PADDING = 4 * U;

        // ---- tooltip (pTooltip) ----

        public static readonly float TOOLTIP_FONT_SIZE = Text(10);

        public static readonly Color4 TOOLTIP_BACKGROUND = new Color4(10, 10, 10, 230);

        public static readonly Color4 TOOLTIP_BORDER_COLOUR = new Color4(80, 80, 80, 255);

        public const float TOOLTIP_BORDER = 1;

        public const float TOOLTIP_CORNER_RADIUS = 4;

        public const float TOOLTIP_MAX_WIDTH = 400 * U;

        public const float TOOLTIP_PADDING_H = 3 * U;

        public const float TOOLTIP_PADDING_V = 1 * U;

        public const double TOOLTIP_FADE_DURATION = 200;

        // ---- back button (BackButton, unskinned) ----

        public const float BACK_LAYER_WIDTH = 160;

        public const float BACK_LAYER_HEIGHT = 44;

        public const float BACK_LAYER_BOTTOM = 14;

        public const float BACK_LAYER_SHADOW = 4;

        public const float BACK_LAYER_INSET = 11;

        public const float BACK_LAYER_SHEAR = 8f / BACK_LAYER_HEIGHT;

        /// <summary>
        /// Right edges of the left (icon) and right (text) layers when contracted and when hovered, from the screen's left edge.
        /// </summary>
        public const float BACK_LEFT_CONTRACTED = 22 * U;

        public const float BACK_LEFT_EXPANDED = 40 * U;

        public const float BACK_RIGHT_CONTRACTED = 60 * U;

        public const float BACK_RIGHT_EXPANDED = 86 * U;

        public const float BACK_ICON_CONTRACTED = 9.166666f * U;

        public const float BACK_ICON_EXPANDED = 16.666666f * U;

        public const float BACK_CONTENT_Y = 21 * U;

        public static readonly float BACK_FONT_SIZE = Text(15);

        public static readonly float BACK_ICON_SIZE = Text(18) * 0.85f;

        public const float BACK_TEXT_ALLOWANCE = 38 * U;

        public static readonly Color4 BACK_IDLE = new Color4(238, 51, 153, 255);

        public static readonly Color4 BACK_ACTIVE = new Color4(187, 17, 119, 255);

        public const double BACK_HOVER_DURATION = 600;

        public const double BACK_CLICK_DURATION = 400;

        public static readonly float CATEGORY_FONT_SIZE = Text(24);

        public const float CATEGORY_INACTIVE_ALPHA = 0.4f;

        public const float CATEGORY_HEIGHT = 10 * U;

        // ---- layout (Options.performLayout) ----

        public const float HEADER_X = 20 * U;

        public const float ELEMENT_X = 20 * U;

        public const float ELEMENT_WIDTH = 244 * U;

        public const float ELEMENT_GAP = 10 * U;

        public const float SECTION_PADDING_BEFORE = 20 * U;

        public const float SECTION_LINE_X = 15 * U;

        public const float SECTION_LINE_WIDTH = 2 * U;

        public static readonly Color4 SECTION_LINE_COLOUR = new Color4(255, 255, 255, 40);

        public static readonly Color4 HOVER_COLOUR = new Color4(8, 8, 8, 255);

        public const float HOVER_ALPHA = 0.7f;

        public const double HOVER_DURATION = 140;

        // ---- "modified" indicator (OptionElement.defaultLine) ----

        public const float INDICATOR_X = ELEMENT_X - 5 * U;

        public const float INDICATOR_WIDTH = 6 * 1.6f * 2;

        public static readonly Color4 INDICATOR_COLOUR = new Color4(255, 186, 0, 255);

        // ---- text ----

        public static readonly float LABEL_FONT_SIZE = Text(12);

        public static readonly float HEADER_FONT_SIZE = Text(12);

        public static readonly Color4 WARNING_TEXT_COLOUR = new Color4(255, 198, 23, 255);


        public const float CHECKBOX_SCALE = 0.8f;

        public const float CIRCLE_SIZE = 16;

        public const float CHECKBOX_CIRCLE_CENTRE = 8 * U;

        public const float CHECKBOX_LABEL_X = 20 * CHECKBOX_SCALE * U;

        public const double CHECKBOX_POP_DURATION = 350;

        // ---- slider (pSliderBar) ----

        public const float SLIDER_LABEL_GAP = 5 * U;

        public const float SLIDER_LINE_HEIGHT = 1.5f;

        public const float SLIDER_NUB_SIZE = CIRCLE_SIZE;

        public const double SLIDER_NUB_MOVE_DURATION = 100;

        // ---- dropdown (OptionDropdown / pDropdown) ----

        public const float DROPDOWN_LABEL_GAP = 5 * U;

        public static readonly float DROPDOWN_FONT_SIZE = Text(13);

        public const float DROPDOWN_HEIGHT = 15 * U;

        public static readonly Color4 DROPDOWN_BACKGROUND = new Color4(0, 0, 0, 128);

        /// <summary>
        /// Hovered main box and options use <c>NEW_SKIN_COLOUR_MAIN_DARKER</c>.
        /// </summary>
        public static readonly Color4 DROPDOWN_HIGHLIGHT = new Color4(187, 17, 119, 255);

        public static readonly float DROPDOWN_OPTION_FONT_SIZE = Text(12);

        public const float DROPDOWN_OPTION_HEIGHT = 17 * U;

        public static readonly Color4 DROPDOWN_OPTION_BACKGROUND = new Color4(0, 0, 0, 240);

        // ---- text box (OptionTextbox / pTextBox) ----

        public const float TEXTBOX_GAP = 5 * U;

        public const float TEXTBOX_WIDTH = 239 * U;

        public const float TEXTBOX_BORDER = 2;

        public static readonly Color4 TEXTBOX_BORDER_COLOUR = new Color4(180, 180, 180, 255);

        public static readonly Color4 TEXTBOX_BACKGROUND = new Color4(50, 50, 50, 80);

        public static readonly Color4 TEXTBOX_BACKGROUND_FOCUSED = new Color4(50, 50, 50, 200);

        // ---- button (OptionButton / pButton) ----

        public const float BUTTON_HEIGHT = 20 * U;

        public const int BUTTON_IDLE_DARKEN = 20;

        public const double BUTTON_HOVER_DURATION = 50;

        public const double BUTTON_FLASH_DURATION = 400;
    }
}
