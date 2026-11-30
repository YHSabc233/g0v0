// Copyright (c) ppy Pty Ltd <contact@ppy.sh> & GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE & LICENCE-OSU file in the repository root for full licence text.

using System;
using System.Collections.Specialized;
using System.Diagnostics;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Input.Events;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.UserInterface;
using osu.Game.Localisation;
using osu.Game.Online.Placeholders;
using osu.Game.Scoring;
using osu.Game.Screens.Ranking.Statistics;
using osu.Game.Screens.RankingV2;
using osuTK;

namespace osu.Game.Screens.Ranking
{
    /// <summary>
    /// The default results layout: the carousel of score panels, the statistics of the expanded one, and the button bar below.
    /// </summary>
    /// <remarks>
    /// Its parts are created in the constructor, so that the screens hosting it directly can adjust them as they load.
    /// </remarks>
    public partial class ClassicResultsBody : CompositeDrawable, IResultsDisplay
    {
        private static readonly float screen_height = 768 - TwoLayerButton.SIZE_EXTENDED.Y;

        public ScorePanelList ScorePanelList { get; }

        public VerticalScrollContainer VerticalScrollContent { get; }

        public StatisticsPanel StatisticsPanel { get; }

        private readonly IResultsScreenV2 results;
        private readonly Drawable bottomPanel;
        private readonly FillFlowContainer buttons;
        private readonly Container<ScorePanel> detachedPanelContainer;
        private readonly bool allowRetry;

        private readonly Bindable<ScoreInfo?> selectedScore = new Bindable<ScoreInfo?>();
        private readonly IBindableList<ScoreInfo> scores = new BindableList<ScoreInfo>();

        private ScorePanel? detachedPanel;
        private bool placeholderShown;

        /// <param name="results">The results screen presented.</param>
        /// <param name="allowRetry">Whether the play can be retried from here.</param>
        public ClassicResultsBody(IResultsScreenV2 results, bool allowRetry)
        {
            this.results = results;
            this.allowRetry = allowRetry;

            RelativeSizeAxes = Axes.Both;

            ((IBindable<ScoreInfo?>)selectedScore).BindTo(results.SelectedScore);

            InternalChild = new GridContainer
            {
                RelativeSizeAxes = Axes.Both,
                Content = new[]
                {
                    new Drawable[]
                    {
                        VerticalScrollContent = new VerticalScrollContainer
                        {
                            RelativeSizeAxes = Axes.Both,
                            ScrollbarVisible = false,
                            Child = new Container
                            {
                                RelativeSizeAxes = Axes.Both,
                                Children = new Drawable[]
                                {
                                    StatisticsPanel = new StatisticsPanel
                                    {
                                        RelativeSizeAxes = Axes.Both,
                                        Score = { BindTarget = selectedScore },
                                        AchievedScore = results.IsLocalPlay ? results.PlayedScore : null,
                                    },
                                    ScorePanelList = new ScorePanelList
                                    {
                                        RelativeSizeAxes = Axes.Both,
                                        PostExpandAction = () => StatisticsPanel.ToggleVisibility()
                                    },
                                    detachedPanelContainer = new Container<ScorePanel>
                                    {
                                        RelativeSizeAxes = Axes.Both
                                    },
                                }
                            }
                        },
                    },
                    new[]
                    {
                        bottomPanel = new Container
                        {
                            Anchor = Anchor.BottomLeft,
                            Origin = Anchor.BottomLeft,
                            RelativeSizeAxes = Axes.X,
                            Height = TwoLayerButton.SIZE_EXTENDED.Y,
                            Alpha = 0,
                            Children = new Drawable[]
                            {
                                new Box
                                {
                                    RelativeSizeAxes = Axes.Both,
                                    Colour = Color4Extensions.FromHex("#333")
                                },
                                buttons = new FillFlowContainer
                                {
                                    Anchor = Anchor.Centre,
                                    Origin = Anchor.Centre,
                                    AutoSizeAxes = Axes.Both,
                                    Spacing = new Vector2(5),
                                    Direction = FillDirection.Horizontal
                                },
                            }
                        }
                    }
                },
                RowDimensions = new[]
                {
                    new Dimension(),
                    new Dimension(GridSizeMode.AutoSize)
                }
            };

            // the selection is the screen's (it can change elsewhere, as from the overlays), and clicking a panel changes it there.
            ScorePanelList.SelectedScore.Value = selectedScore.Value;
            ScorePanelList.SelectedScore.BindValueChanged(s =>
            {
                if (s.NewValue != null && !s.NewValue.Equals(selectedScore.Value))
                    results.SelectScore(s.NewValue);
            });
            selectedScore.BindValueChanged(s => ScorePanelList.SelectedScore.Value = s.NewValue);
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            var score = results.PlayedScore;
            bool allowWatchingReplay = results.AllowWatchingReplay.Value;

            if (allowWatchingReplay)
            {
                buttons.Add(new ReplayDownloadButton(selectedScore.Value)
                {
                    Score = { BindTarget = selectedScore },
                    Width = 300
                });
            }

            if (allowRetry)
                buttons.Add(new RetryButton { Width = 300 });

            if (score?.BeatmapInfo != null)
                buttons.Add(new CollectionButton(score.BeatmapInfo));

            if (score?.BeatmapInfo?.BeatmapSet != null && score.BeatmapInfo.BeatmapSet.OnlineID > 0)
                buttons.Add(new FavouriteButton(score.BeatmapInfo.BeatmapSet));
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            scores.BindTo(results.Scores);
            scores.BindCollectionChanged(onScoresChanged, true);

            results.ScorePositionChanged += onScorePositionChanged;
            results.ScoresFetched += onScoresFetched;

            StatisticsPanel.State.BindValueChanged(onStatisticsStateChanged, true);

            bottomPanel.FadeTo(1, 250);
        }

        protected override void Update()
        {
            base.Update();

            if (ScorePanelList.IsScrolledToStart)
                results.RequestMoreScores(-1);
            else if (ScorePanelList.IsScrolledToEnd)
                results.RequestMoreScores(1);
        }

        private void onScoresChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            switch (e.Action)
            {
                case NotifyCollectionChangedAction.Add:
                    Debug.Assert(e.NewItems != null);

                    foreach (var s in e.NewItems.Cast<ScoreInfo>())
                    {
                        // only show flair / animation when arriving after watching a play that isn't autoplay.
                        var panel = ScorePanelList.AddScore(s, ReferenceEquals(s, results.PlayedScore) && results.ShowFlair);

                        if (detachedPanel != null)
                            panel.Alpha = 0;
                    }

                    break;
            }
        }

        private void onScorePositionChanged(ScoreInfo score)
        {
            var panel = ScorePanelList.GetScorePanels().FirstOrDefault(p => p.Score.Equals(score));

            if (panel != null)
                panel.ScorePosition.Value = score.Position;
        }

        private void onScoresFetched()
        {
            if (!ScorePanelList.IsEmpty || placeholderShown)
                return;

            // This can happen if for example a beatmap that is part of a playlist hasn't been played yet.
            placeholderShown = true;
            VerticalScrollContent.Add(new MessagePlaceholder(LeaderboardStrings.NoRecordsYet));
        }

        public bool OnSelect()
        {
            if (selectedScore.Value != null)
                StatisticsPanel.ToggleVisibility();

            return true;
        }

        public bool OnBack()
        {
            if (StatisticsPanel.State.Value != Visibility.Visible)
                return false;

            StatisticsPanel.Hide();
            return true;
        }

        private void onStatisticsStateChanged(ValueChangedEvent<Visibility> state)
        {
            if (state.NewValue == Visibility.Visible)
            {
                Debug.Assert(selectedScore.Value != null);
                // Detach the panel in its original location, and move into the desired location in the local container.
                var expandedPanel = ScorePanelList.GetPanelForScore(selectedScore.Value);
                var screenSpacePos = expandedPanel.ScreenSpaceDrawQuad.TopLeft;

                // Detach and move into the local container.
                ScorePanelList.Detach(expandedPanel);
                detachedPanelContainer.Add(expandedPanel);

                // Move into its original location in the local container first, then to the final location.
                float origLocation = detachedPanelContainer.ToLocalSpace(screenSpacePos).X;
                expandedPanel.MoveToX(origLocation)
                             .Then()
                             .MoveToX(StatisticsPanel.SIDE_PADDING, 400, Easing.OutElasticQuarter);

                // Hide contracted panels.
                foreach (var contracted in ScorePanelList.GetScorePanels().Where(p => p.State == PanelState.Contracted))
                    contracted.FadeOut(150, Easing.OutQuint);
                ScorePanelList.HandleInput = false;

                results.SetBackgroundDimmed(true);

                detachedPanel = expandedPanel;
            }
            else if (detachedPanel != null)
            {
                var screenSpacePos = detachedPanel.ScreenSpaceDrawQuad.TopLeft;

                // Remove from the local container and re-attach.
                detachedPanelContainer.Remove(detachedPanel, false);
                ScorePanelList.Attach(detachedPanel);

                // Move into its original location in the attached container first, then to the final location.
                float origLocation = detachedPanel.Parent!.ToLocalSpace(screenSpacePos).X;
                detachedPanel.MoveToX(origLocation)
                             .Then()
                             .MoveToX(0, 250, Easing.OutElasticQuarter);

                // Show contracted panels.
                foreach (var contracted in ScorePanelList.GetScorePanels().Where(p => p.State == PanelState.Contracted))
                    contracted.FadeIn(150, Easing.OutQuint);
                ScorePanelList.HandleInput = true;

                results.SetBackgroundDimmed(false);

                detachedPanel = null;
            }
        }

        protected override void Dispose(bool isDisposing)
        {
            base.Dispose(isDisposing);

            results.ScorePositionChanged -= onScorePositionChanged;
            results.ScoresFetched -= onScoresFetched;
        }

        public partial class VerticalScrollContainer : OsuScrollContainer
        {
            protected override Container<Drawable> Content => content;

            private readonly Container content;

            protected override bool OnScroll(ScrollEvent e) => !e.ControlPressed && !e.AltPressed && !e.ShiftPressed && !e.SuperPressed;

            public VerticalScrollContainer()
            {
                Masking = false;

                base.Content.Add(content = new Container { RelativeSizeAxes = Axes.X });
            }

            protected override void Update()
            {
                base.Update();
                content.Height = Math.Max(screen_height, DrawHeight);
            }
        }
    }
}
