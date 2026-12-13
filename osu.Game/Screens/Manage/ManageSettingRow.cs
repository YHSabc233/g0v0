// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Cursor;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Localisation;
using osu.Game.Localisation;
using osuTK;

namespace osu.Game.Screens.Manage
{
    /// <summary>
    /// A single setting of an installation's configuration file.
    /// </summary>
    public partial class ManageSettingRow : ManageEntryRow
    {
        private const float icon_width = 34;
        private const float value_width = 240;

        private readonly ManageSettingEntry setting;
        private readonly IManageEntryActions actions;

        public ManageSettingRow(ManageSettingEntry setting, IManageEntryActions actions)
            : base(setting.Key, setting.Key, setting.SearchText, false)
        {
            this.setting = setting;
            this.actions = actions;

            Actions.Add(new ManageRowButton(FontAwesome.Solid.Pen, ManageScreenStrings.Edit, () => _ = actions.EditSettingAsync(setting)));
        }

        protected override Drawable CreateRowContent()
        {
            string typeDescription = setting.Type switch
            {
                ManageSettingType.Boolean => ManageScreenStrings.SettingTypeBoolean.ToString(),
                ManageSettingType.Number => ManageScreenStrings.SettingTypeNumber.ToString(),
                _ => ManageScreenStrings.SettingTypeText.ToString(),
            };

            return new GridContainer
            {
                RelativeSizeAxes = Axes.X,
                AutoSizeAxes = Axes.Y,
                ColumnDimensions = new[]
                {
                    new Dimension(GridSizeMode.Absolute, icon_width),
                    new Dimension(),
                    new Dimension(GridSizeMode.Absolute, value_width),
                },
                RowDimensions = new[] { new Dimension(GridSizeMode.Absolute, ROW_HEIGHT) },
                Content = new[]
                {
                    new Drawable?[]
                    {
                        new Container
                        {
                            RelativeSizeAxes = Axes.Both,
                            Child = new ManageTooltipSpriteIcon
                            {
                                Anchor = Anchor.CentreLeft,
                                Origin = Anchor.CentreLeft,
                                Size = new Vector2(ICON_SIZE),
                                Icon = ManageIconLookup.GetSettingTypeIcon(setting.Type),
                                TooltipText = ManageScreenStrings.SettingTypeTooltip(typeDescription),
                            },
                        },
                        new ManageTooltipContainer
                        {
                            RelativeSizeAxes = Axes.Both,
                            TooltipText = ManageScreenStrings.SettingTooltip(setting.Key, typeDescription),
                            Child = new ManageRowText(mono: true) { Anchor = Anchor.CentreLeft, Origin = Anchor.CentreLeft, Text = setting.Name },
                        },
                        new Container
                        {
                            RelativeSizeAxes = Axes.Both,
                            Padding = new MarginPadding { Left = 10 },
                            Child = new ManageRowText(SECONDARY_TEXT_SIZE, dim: true) { Anchor = Anchor.CentreLeft, Origin = Anchor.CentreLeft, Text = setting.Value },
                        },
                    },
                },
            };
        }
    }

    /// <summary>
    /// A container which explains itself when hovered.
    /// </summary>
    public partial class ManageTooltipContainer : Container, IHasTooltip
    {
        public LocalisableString TooltipText { get; set; }
    }
}
