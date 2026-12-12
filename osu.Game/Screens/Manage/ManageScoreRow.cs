// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Sprites;
using osu.Game.Graphics;
using osu.Game.Localisation;
using osuTK;

namespace osu.Game.Screens.Manage
{
    /// <summary>
    /// A stored replay of one installation.
    /// </summary>
    public partial class ManageScoreRow : ManageEntryRow
    {
        private const float icon_width = 34;
        private const float difficulty_width = 150;
        private const float player_width = 150;
        private const float date_width = 150;

        private readonly ManageScoreEntry score;
        private readonly IManageEntryActions actions;

        public ManageScoreRow(ManageScoreEntry score, IManageEntryActions actions)
            : base(score.Key, $@"{score.Player} - {score.BeatmapDescription}", score.SearchText)
        {
            this.score = score;
            this.actions = actions;

            Actions.AddRange(new Drawable[]
            {
                new ManageRowButton(FontAwesome.Solid.FileExport, ManageScreenStrings.Export, () => _ = actions.ExportAsync(ManageContentType.Replays, score.Key)),
                new ManageRowButton(OsuIcon.Delete, ManageScreenStrings.Delete, () => _ = actions.DeleteAsync(ManageContentType.Replays, score.Key, DisplayName)),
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
                new Dimension(GridSizeMode.Absolute, difficulty_width),
                new Dimension(GridSizeMode.Absolute, player_width),
                new Dimension(GridSizeMode.Absolute, date_width),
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
                            Icon = ManageIconLookup.GetRulesetIcon(score.RulesetShortName),
                        },
                    },
                    new Container
                    {
                        RelativeSizeAxes = Axes.Both,
                        Child = new ManageRowText { Anchor = Anchor.CentreLeft, Origin = Anchor.CentreLeft, Text = score.BeatmapName },
                    },
                    new Container
                    {
                        RelativeSizeAxes = Axes.Both,
                        Padding = new MarginPadding { Left = 10 },
                        Child = new ManageRowText(12, dim: true) { Anchor = Anchor.CentreLeft, Origin = Anchor.CentreLeft, Text = score.DifficultyName },
                    },
                    new Container
                    {
                        RelativeSizeAxes = Axes.Both,
                        Padding = new MarginPadding { Left = 10 },
                        Child = new ManageRowText(12, dim: true) { Anchor = Anchor.CentreLeft, Origin = Anchor.CentreLeft, Text = score.Player },
                    },
                    new Container
                    {
                        RelativeSizeAxes = Axes.Both,
                        Padding = new MarginPadding { Left = 10 },
                        Child = new ManageRowText(12, dim: true)
                        {
                            Anchor = Anchor.CentreLeft,
                            Origin = Anchor.CentreLeft,
                            Text = score.Date.ToLocalTime().ToString(@"g"),
                        },
                    },
                },
            },
        };
    }
}
