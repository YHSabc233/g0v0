// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Localisation;
using osu.Game.Graphics.Containers;
using osu.Game.Localisation;
using osuTK;

namespace osu.Game.Screens.Manage
{
    /// <summary>
    /// The statistics tab: a summary of what an installation contains.
    /// </summary>
    public partial class ManageStatisticsView : Container
    {
        private readonly FillFlowContainer flow;

        public ManageStatisticsView()
        {
            RelativeSizeAxes = Axes.Both;

            AddInternal(new OsuScrollContainer
            {
                RelativeSizeAxes = Axes.Both,
                Child = flow = new FillFlowContainer
                {
                    RelativeSizeAxes = Axes.X,
                    AutoSizeAxes = Axes.Y,
                    Direction = FillDirection.Vertical,
                    Spacing = new Vector2(0, 2),
                    Padding = new MarginPadding { Bottom = 20 },
                },
            });
        }

        /// <summary>
        /// Shows the supplied statistics.
        /// </summary>
        public void Display(ManageStatistics? statistics)
        {
            flow.Clear();

            if (statistics == null)
                return;

            string unknown = ManageScreenStrings.Unknown.ToString();

            addRow(ManageScreenStrings.StatisticsClientVersion, statistics.ClientVersion ?? unknown);
            addRow(ManageScreenStrings.StatisticsDatabaseVersion, statistics.DatabaseVersion ?? "—");
            LocalisableString unavailable = statistics.IsComplete ? ManageScreenStrings.Unknown : @"—";
            addRow(ManageScreenStrings.StatisticsBeatmapSets, formatCount(statistics.BeatmapSets));
            addRow(ManageScreenStrings.StatisticsDifficulties, formatCount(statistics.Difficulties));
            addRow(ManageScreenStrings.StatisticsSkins, formatCount(statistics.Skins));
            addRow(ManageScreenStrings.StatisticsCollections, formatCount(statistics.Collections));
            addRow(ManageScreenStrings.StatisticsReplays, formatCount(statistics.Replays));
            addRow(ManageScreenStrings.StatisticsRulesets, formatCount(statistics.Rulesets));
            addRow(ManageScreenStrings.StatisticsStorage, statistics.StorageBytes is long bytes ? formatSize(bytes) : unavailable);

            LocalisableString formatCount(int? count) => count is int value ? value.ToString() : unavailable;

            if (statistics.IsComplete)
                return;

            flow.Add(new ManageRowText(ManageEntryRow.SECONDARY_TEXT_SIZE, dim: true)
            {
                Margin = new MarginPadding { Left = 12, Top = 6 },
                Text = ManageScreenStrings.Loading,
            });
        }

        private void addRow(LocalisableString label, LocalisableString value)
        {
            flow.Add(new GridContainer
            {
                RelativeSizeAxes = Axes.X,
                AutoSizeAxes = Axes.Y,
                ColumnDimensions = new[]
                {
                    new Dimension(),
                    new Dimension(GridSizeMode.AutoSize),
                },
                RowDimensions = new[] { new Dimension(GridSizeMode.AutoSize) },
                Padding = new MarginPadding { Vertical = 4, Horizontal = 12 },
                Content = new[]
                {
                    new Drawable?[]
                    {
                        new ManageRowText(ManageEntryRow.SECONDARY_TEXT_SIZE, dim: true) { Anchor = Anchor.CentreLeft, Origin = Anchor.CentreLeft, Text = label },
                        new ManageRowText(ManageEntryRow.SECONDARY_TEXT_SIZE, fill: false) { Anchor = Anchor.CentreRight, Origin = Anchor.CentreRight, Text = value, Margin = new MarginPadding { Left = 20 } },
                    },
                },
            });
        }

        private static string formatSize(long bytes)
        {
            string[] units = { @"B", @"KB", @"MB", @"GB", @"TB" };
            double size = bytes;
            int unit = 0;

            while (size >= 1024 && unit < units.Length - 1)
            {
                size /= 1024;
                unit++;
            }

            return $@"{size:0.##} {units[unit]}";
        }
    }
}
