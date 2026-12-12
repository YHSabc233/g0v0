// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Sprites;
using osu.Game.Graphics.UserInterface;
using osu.Game.Graphics.UserInterfaceV2;
using osu.Game.Localisation;
using osu.Game.Overlays;
using osu.Game.Overlays.Dialog;

namespace osu.Game.Screens.Manage
{
    /// <summary>
    /// Asks for a new value of a configuration entry, in the shape that suits its type.
    /// </summary>
    public partial class ManageSettingEditDialog : PopupDialog
    {
        [Cached]
        private readonly OverlayColourProvider colours = new OverlayColourProvider(OverlayColourScheme.Blue);

        public ManageSettingEditDialog(ManageSettingEntry setting, Action<string> onSave)
        {
            HeaderText = ManageScreenStrings.EditSetting(setting.Key);
            BodyText = ManageScreenStrings.SettingTypeTooltip(getTypeName(setting.Type));
            Icon = FontAwesome.Solid.Pen;

            Func<string> readValue;

            switch (setting.Type)
            {
                case ManageSettingType.Boolean:
                    var toggle = new SwitchButton
                    {
                        Anchor = Anchor.CentreLeft,
                        Origin = Anchor.CentreLeft,
                        Current = { Value = bool.TryParse(setting.Value, out bool parsed) && parsed },
                    };

                    MainContent.Add(createField(toggle));

                    readValue = () => toggle.Current.Value ? @"true" : @"false";
                    break;

                default:
                    var textBox = new OsuTextBox
                    {
                        RelativeSizeAxes = Axes.X,
                        Height = 40,
                        Text = setting.Value,
                    };

                    MainContent.Add(createField(textBox));

                    readValue = () => textBox.Text;
                    break;
            }

            Buttons = new PopupDialogButton[]
            {
                new PopupDialogOkButton
                {
                    Text = ManageScreenStrings.Save,
                    Action = () => onSave(readValue()),
                },
                new PopupDialogCancelButton
                {
                    Text = ManageScreenStrings.Cancel,
                },
            };
        }

        private static Drawable createField(Drawable field) => new Container
        {
            RelativeSizeAxes = Axes.X,
            AutoSizeAxes = Axes.Y,
            Margin = new MarginPadding { Top = 10 },
            Child = field,
        };

        private static string getTypeName(ManageSettingType type) => type switch
        {
            ManageSettingType.Boolean => ManageScreenStrings.SettingTypeBoolean.ToString(),
            ManageSettingType.Number => ManageScreenStrings.SettingTypeNumber.ToString(),
            _ => ManageScreenStrings.SettingTypeText.ToString(),
        };
    }
}
