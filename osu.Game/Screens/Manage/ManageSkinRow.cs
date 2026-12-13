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
    /// A skin of one installation.
    /// </summary>
    public partial class ManageSkinRow : ManageEntryRow
    {
        private const float icon_width = 34;
        private const float author_width = 200;

        private readonly ManageSkinEntry skin;
        private readonly IManageEntryActions actions;

        public ManageSkinRow(ManageSkinEntry skin, IManageEntryActions actions)
            : base(skin.Key, skin.Name, skin.SearchText)
        {
            this.skin = skin;
            this.actions = actions;

            bool editable = !skin.BuiltIn;
            Selected.Disabled = !editable;

            Actions.AddRange(new Drawable[]
            {
                ManageRowButton.Export(() => _ = actions.ExportAsync(ManageContentType.Skins, skin.Key), editable),
                ManageRowButton.Delete(() => _ = actions.DeleteAsync(ManageContentType.Skins, skin.Key, DisplayName), editable),
            });
        }

        protected override Drawable CreateRowContent() => new GridContainer
        {
            RelativeSizeAxes = Axes.X,
            AutoSizeAxes = Axes.Y,
            ColumnDimensions = new[]
            {
                new Dimension(GridSizeMode.Absolute, icon_width),
                new Dimension(),
                new Dimension(GridSizeMode.Absolute, author_width),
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
                            Icon = skin.BuiltIn ? FontAwesome.Solid.Lock : FontAwesome.Solid.Download,
                            TooltipText = skin.BuiltIn ? ManageScreenStrings.BuiltInSkin : ManageScreenStrings.LegacySkin,
                        },
                    },
                    new Container
                    {
                        RelativeSizeAxes = Axes.Both,
                        Child = new ManageRowText { Anchor = Anchor.CentreLeft, Origin = Anchor.CentreLeft, Text = skin.Name },
                    },
                    new Container
                    {
                        RelativeSizeAxes = Axes.Both,
                        Padding = new MarginPadding { Left = 10 },
                        Child = new ManageRowText(dim: true) { Anchor = Anchor.CentreLeft, Origin = Anchor.CentreLeft, Text = skin.Creator },
                    },
                },
            },
        };
    }

    /// <summary>
    /// An icon which explains itself when hovered.
    /// </summary>
    public partial class ManageTooltipSpriteIcon : SpriteIcon, IHasTooltip
    {
        public LocalisableString TooltipText { get; set; }
    }
}
