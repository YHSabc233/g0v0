// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Graphics;
using osu.Framework.Localisation;
using osu.Game.Graphics.UserInterfaceV2;

namespace osu.Game.Overlays.Settings.Templates.Stable
{
    /// <summary>
    /// Toggling pops the circle, and clicking anywhere on the row toggles it.
    /// </summary>
    public partial class StableCheckbox : StableSettingsControlItem
    {
        private readonly FormCheckBox control;

        public StableCheckbox(SettingsItemV2 item, FormCheckBox control)
            : base(item)
        {
            this.control = control;
        }

        public override LocalisableString TooltipContent => control.HintText;

        protected override Drawable CreateContent()
        {
            var checkbox = new StableCheckboxControl(control.Caption, wrapLabel: true)
            {
                Current = control.Current,
                // the whole row toggles it.
                ToggleOnClick = false,
            };

            checkbox.Current.ValueChanged += _ => NotifySettingChanged();
            return checkbox;
        }

        protected override void OnRowClicked()
        {
            if (!control.Current.Disabled)
                control.Current.Value = !control.Current.Value;
        }
    }
}
