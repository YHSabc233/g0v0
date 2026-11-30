// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Numerics;
using osu.Framework.Graphics;
using osu.Game.Graphics.UserInterfaceV2;

namespace osu.Game.Overlays.Settings.Templates
{
    internal interface ISettingsControlVisitor
    {
        Drawable VisitCheckBox(SettingsItemV2 item, FormCheckBox control);

        Drawable VisitSlider<T>(SettingsItemV2 item, FormSliderBar<T> control)
            where T : struct, INumber<T>, IMinMaxValue<T>;

        Drawable VisitDropdown<T>(SettingsItemV2 item, FormDropdown<T> control);

        Drawable VisitTextBox(SettingsItemV2 item, FormTextBox control);
    }

    internal interface ISettingsControlTemplateTarget
    {
        /// <summary>
        /// Whether this control instance is a custom subclass whose own BDL / LoadComplete lifecycle must still execute
        /// (for example <c>LegacyAudioCheckbox</c> or <c>RendererDropdown</c>).
        /// </summary>
        bool RequiresControlLifecycle { get; }

        Drawable AcceptTemplateVisitor(SettingsItemV2 item, ISettingsControlVisitor visitor);
    }
}
