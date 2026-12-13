// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Linq;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Sprites;
using osu.Game.Localisation;
using osu.Game.Overlays;
using osuTK;

namespace osu.Game.Screens.Manage
{
    /// <summary>
    /// A beatmap set of one installation, expandable into its individual difficulties.
    /// </summary>
    public partial class ManageBeatmapSetRow : ManageEntryRow
    {
        private const float id_width = 64;
        private const float icon_width = 34;
        private const float artist_width = 180;
        private const float mapper_width = 150;

        /// <summary>
        /// Shown in place of an identifier the installation does not record.
        /// </summary>
        private const string missing_id = "—";

        private readonly ManageBeatmapSetEntry set;
        private readonly IManageEntryActions actions;
        private readonly bool canToggleHidden;

        public ManageBeatmapSetRow(ManageBeatmapSetEntry set, IManageEntryActions actions, bool canToggleHidden)
            : base(set.Key, string.IsNullOrEmpty(set.Artist) ? set.Title : $"{set.Artist} - {set.Title}", set.SearchText, true, true)
        {
            this.set = set;
            this.actions = actions;
            this.canToggleHidden = canToggleHidden;

            Actions.AddRange(new Drawable[]
            {
                ManageRowButton.Export(() => _ = actions.ExportAsync(ManageContentType.Beatmaps, set.Key)),
                ManageRowButton.Delete(() => _ = actions.DeleteAsync(ManageContentType.Beatmaps, set.Key, DisplayName)),
            });
        }

        protected override Drawable CreateRowContent() => new GridContainer
        {
            RelativeSizeAxes = Axes.X,
            AutoSizeAxes = Axes.Y,
            ColumnDimensions = new[]
            {
                new Dimension(GridSizeMode.Absolute, id_width),
                new Dimension(GridSizeMode.Absolute, icon_width),
                new Dimension(),
                new Dimension(GridSizeMode.Absolute, artist_width),
            },
            RowDimensions = new[] { new Dimension(GridSizeMode.Absolute, ROW_HEIGHT) },
            Content = new[]
            {
                new Drawable?[]
                {
                    new Container
                    {
                        RelativeSizeAxes = Axes.Both,
                        Padding = new MarginPadding { Right = 8 },
                        Child = new ManageRowText(SECONDARY_TEXT_SIZE, mono: true, dim: true)
                        {
                            Anchor = Anchor.CentreRight,
                            Origin = Anchor.CentreRight,
                            Text = string.IsNullOrEmpty(set.DisplayID) ? missing_id : set.DisplayID,
                        },
                    },
                    createRulesetIcon(),
                    new TitleCell
                    {
                        Child = new MarqueeContainer
                        {
                            Anchor = Anchor.CentreLeft,
                            Origin = Anchor.CentreLeft,
                            CreateContent = () => new ManageRowText(fill: false) { Text = set.Title },
                        },
                    },
                    new TitleCell
                    {
                        Padding = new MarginPadding { Left = 10 },
                        Child = new MarqueeContainer
                        {
                            Anchor = Anchor.CentreLeft,
                            Origin = Anchor.CentreLeft,
                            CreateContent = () => new ManageRowText(SECONDARY_TEXT_SIZE, dim: true, fill: false)
                            {
                                Text = set.Artist,
                            },
                        },
                    },
                },
            },
        };

        protected override void AddExpansionContent(Container container)
        {
            container.Add(new FillFlowContainer
            {
                RelativeSizeAxes = Axes.X,
                AutoSizeAxes = Axes.Y,
                Direction = FillDirection.Vertical,
                Spacing = new Vector2(0, 2),
                ChildrenEnumerable = set.Difficulties.Select(createDifficultyLine),
            });
        }

        private Drawable createRulesetIcon()
        {
            string[] rulesets = set.Rulesets.ToArray();

            return new Container
            {
                RelativeSizeAxes = Axes.Both,
                Child = new SpriteIcon
                {
                    Anchor = Anchor.CentreLeft,
                    Origin = Anchor.CentreLeft,
                    Size = new Vector2(ICON_SIZE),
                    Icon = rulesets.Length == 1 ? ManageIconLookup.GetRulesetIcon(rulesets[0]) : ManageIconLookup.MultipleRulesets,
                },
            };
        }

        private Drawable createDifficultyLine(ManageDifficultyEntry difficulty)
        {
            var line = new GridContainer
            {
                RelativeSizeAxes = Axes.X,
                AutoSizeAxes = Axes.Y,
                ColumnDimensions = new[]
                {
                    new Dimension(GridSizeMode.Absolute, id_width),
                    new Dimension(GridSizeMode.Absolute, icon_width),
                    new Dimension(),
                    new Dimension(GridSizeMode.Absolute, mapper_width),
                    new Dimension(GridSizeMode.Absolute, ManageRowButton.SIZE + 8),
                },
                RowDimensions = new[] { new Dimension(GridSizeMode.Absolute, ROW_HEIGHT - 8) },
                Content = new[]
                {
                    new Drawable?[]
                    {
                        new TitleCell
                        {
                            Padding = new MarginPadding { Right = 8 },
                            Child = new ManageRowText(SECONDARY_TEXT_SIZE, mono: true, dim: true)
                            {
                                Anchor = Anchor.CentreRight,
                                Origin = Anchor.CentreRight,
                                Text = difficulty.OnlineID > 0 ? difficulty.OnlineID.ToString() : missing_id,
                            },
                        },
                        new Container
                        {
                            RelativeSizeAxes = Axes.Both,
                            Child = new SpriteIcon
                            {
                                Anchor = Anchor.CentreLeft,
                                Origin = Anchor.CentreLeft,
                                Size = new Vector2(ICON_SIZE),
                                Icon = ManageIconLookup.GetRulesetIcon(difficulty.RulesetShortName),
                            },
                        },
                        new TitleCell
                        {
                            Child = new MarqueeContainer
                            {
                                Anchor = Anchor.CentreLeft,
                                Origin = Anchor.CentreLeft,
                                CreateContent = () => new ManageRowText(fill: false) { Text = difficulty.DifficultyName },
                            }
                        },
                        new TitleCell
                        {
                            Child = new MarqueeContainer
                            {
                                Anchor = Anchor.CentreLeft,
                                Origin = Anchor.CentreLeft,
                                CreateContent = () => new ManageRowText(SECONDARY_TEXT_SIZE, dim: true, fill: false) { Text = difficulty.Mapper },
                            }
                        },
                        new Container
                        {
                            RelativeSizeAxes = Axes.Both,
                            Child = new ManageRowButton(
                                difficulty.Hidden ? FontAwesome.Regular.EyeSlash : FontAwesome.Regular.Eye,
                                canToggleHidden ? (difficulty.Hidden ? ManageScreenStrings.ShowDifficulty : ManageScreenStrings.HideDifficulty) : ManageScreenStrings.ActionUnavailable,
                                () => _ = actions.SetDifficultyHiddenAsync(set, difficulty, !difficulty.Hidden),
                                canToggleHidden),
                        },
                    },
                },
            };

            if (!difficulty.Hidden)
                return line;

            return new Container
            {
                RelativeSizeAxes = Axes.X,
                AutoSizeAxes = Axes.Y,
                Alpha = 0.5f,
                Child = line,
            };
        }

        /// <summary>
        /// The cell holding the title of a set.
        /// </summary>
        /// <remarks>
        /// The marquee scrolls its content but does not clip it, so the cell has to: without masking, a long title is
        /// drawn over the neighbouring columns for as long as it waits for the scroll to begin.
        /// </remarks>
        private partial class TitleCell : Container
        {
            public TitleCell()
            {
                RelativeSizeAxes = Axes.Both;
                Masking = true;
            }
        }
    }
}
