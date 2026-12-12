// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Sprites;
using osu.Game.Graphics.UserInterfaceV2;
using osuTK;

namespace osu.Game.Screens.Manage
{
    /// <summary>
    /// A ruleset of one installation, shown in the same way as the ruleset management section of the settings.
    /// </summary>
    public partial class ManageRulesetRow : ManageEntryRow
    {
        private const float icon_width = 34;
        private const float version_width = 180;
        private const float toggle_width = 62;

        private readonly ManageRulesetEntry ruleset;
        private readonly IManageEntryActions actions;

        public ManageRulesetRow(ManageRulesetEntry ruleset, IManageEntryActions actions)
            : base(ruleset.Key, ruleset.Name, ruleset.SearchText, false)
        {
            this.ruleset = ruleset;
            this.actions = actions;
        }

        protected override Drawable CreateRowContent()
        {
            var toggle = new SwitchButton
            {
                Anchor = Anchor.CentreRight,
                Origin = Anchor.CentreRight,
                Current = { Value = ruleset.Enabled, Disabled = !ruleset.CanToggle },
            };

            toggle.Current.BindValueChanged(e =>
            {
                if (e.NewValue == ruleset.Enabled)
                    return;

                ruleset.Enabled = e.NewValue;
                _ = actions.SetRulesetEnabledAsync(ruleset, e.NewValue);
            });

            Actions.Add(toggle);

            return new GridContainer
            {
                RelativeSizeAxes = Axes.X,
                AutoSizeAxes = Axes.Y,
                ColumnDimensions = new[]
                {
                    new Dimension(GridSizeMode.Absolute, icon_width),
                    new Dimension(),
                    new Dimension(GridSizeMode.Absolute, version_width),
                    new Dimension(GridSizeMode.Absolute, toggle_width),
                },
                RowDimensions = new[] { new Dimension(GridSizeMode.Absolute, ROW_HEIGHT) },
                Content = new[]
                {
                    new Drawable?[]
                    {
                        new Container
                        {
                            RelativeSizeAxes = Axes.Both,
                            Child = new SpriteIcon
                            {
                                Anchor = Anchor.CentreLeft,
                                Origin = Anchor.CentreLeft,
                                Size = new Vector2(14),
                                Icon = ManageIconLookup.GetRulesetIcon(ruleset.ShortName),
                            },
                        },
                        new Container
                        {
                            RelativeSizeAxes = Axes.Both,
                            Child = new ManageRowText { Anchor = Anchor.CentreLeft, Origin = Anchor.CentreLeft, Text = ruleset.Name },
                        },
                        new Container
                        {
                            RelativeSizeAxes = Axes.Both,
                            Padding = new MarginPadding { Left = 10 },
                            Child = new ManageRowText(11, dim: true)
                            {
                                Anchor = Anchor.CentreLeft,
                                Origin = Anchor.CentreLeft,
                                Text = string.IsNullOrEmpty(ruleset.Version) ? "—" : ruleset.Version,
                            },
                        },
                        new Container(),
                    },
                },
            };
        }
    }
}
