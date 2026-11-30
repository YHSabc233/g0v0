// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Localisation;
using osu.Game.Graphics.Sprites;
using osu.Game.Graphics.UserInterfaceV2;
using osuTK;
using M = osu.Game.Overlays.Settings.Templates.Stable.StableOptionsMetrics;

namespace osu.Game.Overlays.Settings.Templates.Stable
{
    /// <summary>
    /// The legacy options text box: the label, then a transparent box with a thin light border below it.
    /// </summary>
    public partial class StableTextBox : StableSettingsControlItem
    {
        private readonly FormTextBox control;

        public StableTextBox(SettingsItemV2 item, FormTextBox control)
            : base(item)
        {
            this.control = control;
        }

        public override LocalisableString TooltipContent => control.HintText;

        protected override Drawable CreateContent()
        {
            var textBox = new StableTextField
            {
                RelativeSizeAxes = Axes.X,
                Width = M.TEXTBOX_WIDTH / M.ELEMENT_WIDTH,
                Height = M.LABEL_FONT_SIZE * 1.5f,
                PlaceholderText = control.PlaceholderText,
                LengthLimit = control.LengthLimit,
                Current = control.Current,
            };

            textBox.Current.ValueChanged += _ => NotifySettingChanged();

            if (control.HasCommitHandler)
            {
                textBox.CommitOnFocusLost = true;
                textBox.OnCommit += (_, _) => control.TriggerCommit();
            }

            return new FillFlowContainer
            {
                RelativeSizeAxes = Axes.X,
                AutoSizeAxes = Axes.Y,
                Direction = FillDirection.Vertical,
                Spacing = new Vector2(0, M.TEXTBOX_GAP),
                Children = new Drawable[]
                {
                    new TruncatingSpriteText
                    {
                        Text = control.Caption,
                        Font = M.Font(M.LABEL_FONT_SIZE),
                        RelativeSizeAxes = Axes.X,
                    },
                    textBox,
                },
            };
        }
    }
}
