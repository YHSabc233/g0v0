// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Extensions.ObjectExtensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Cursor;
using osu.Framework.Graphics.Primitives;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Input.Events;
using osu.Framework.Logging;
using osu.Game.Beatmaps;
using osu.Game.Graphics;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.Sprites;
using osu.Game.Graphics.UserInterface;
using osu.Game.Localisation;
using osu.Game.Online.API;
using osu.Game.Recording.Export;
using osu.Game.Rulesets.Difficulty;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.UI;
using osu.Game.Rulesets.Scoring;
using osu.Game.Scoring;
using osu.Game.Screens.Play;
using osu.Game.Screens.Play.Leaderboards;
using osu.Game.Screens.Ranking;
using osu.Game.Screens.Ranking.Statistics;
using osu.Game.Screens.RankingV2.Argon;
using osu.Game.Screens.RankingV2.Catalogue;
using osu.Game.Screens.RankingV2.Extended;
using osu.Game.Screens.RankingV2.Legacy;
using osu.Game.Screens.Select;
using osu.Game.Skinning;
using osu.Game.Skinning.Select;
using osu.Game.Utils;
using osuTK;
using osuTK.Graphics;
using osuTK.Input;

namespace osu.Game.Screens.RankingV2
{
    /// <summary>
    /// Presents the solo results screen from the skin's layout, in three layers: <see cref="GlobalSkinnableContainers.ResultsBackground"/>
    /// and <see cref="GlobalSkinnableContainers.ResultsForeground"/> stay in place, and <see cref="GlobalSkinnableContainers.Results"/>
    /// between them scrolls. Components anchor to the first page of the scrolling layer (one screen tall); any hanging below it
    /// (like the online ranking) are reached by scrolling down.
    /// </summary>
    /// <remarks>
    /// It also coordinates the entrance animation, the white flash, the legacy back button, the scores' mods and the overlays opened from
    /// the components.
    /// </remarks>
    [Cached]
    public partial class SkinnableResultsView : CompositeDrawable
    {
        private const float scrolled_down_distance = 32;

        public event Action? ChromeStateChanged;

        public bool HasArgonFooter { get; private set; }

        public bool IsAnimating { get; private set; }

        /// <summary>
        /// What the skin's layout presents, as decided by the screen.
        /// </summary>
        public readonly Bindable<ResultsPresentation> Presentation = new Bindable<ResultsPresentation>();

        /// <summary>
        /// Whether the scrolling layer is scrolled away from its first page.
        /// </summary>
        public IBindable<bool> IsScrolledDown => isScrolledDown;

        private readonly BindableBool isScrolledDown = new BindableBool();

        [Cached]
        private readonly Bindable<IReadOnlyList<Mod>> scoreMods = new Bindable<IReadOnlyList<Mod>>(Array.Empty<Mod>());

        [Cached(typeof(IBindable<IReadOnlyList<Mod>>))]
        private readonly IBindable<IReadOnlyList<Mod>> readonlyScoreMods;

        [Resolved]
        private IBindable<IScoreInfo> score { get; set; } = null!;

        [Resolved]
        private IResultsScreenV2? results { get; set; }

        [Resolved]
        private IAPIProvider api { get; set; } = null!;

        [Resolved]
        private ReplayVideoExporter? replayVideoExporter { get; set; }

        [Resolved]
        private IBindable<WorkingBeatmap> beatmap { get; set; } = null!;

        [Resolved]
        private OsuColour colours { get; set; } = null!;

        private readonly IBindable<IScoreInfo> scoreCopy = new Bindable<IScoreInfo>();

        [Cached(typeof(IBindable<StarDifficulty>))]
        private readonly Bindable<StarDifficulty> starDifficulty = new Bindable<StarDifficulty>();

        [Cached(typeof(IBindable<double?>))]
        private readonly Bindable<double?> calculatedPerformance = new Bindable<double?>();

        [Cached(typeof(IBindable<PerformanceBreakdown?>))]
        private readonly Bindable<PerformanceBreakdown?> performanceBreakdown = new Bindable<PerformanceBreakdown?>();

        [Resolved]
        private BeatmapDifficultyCache difficultyCache { get; set; } = null!;

        private CancellationTokenSource? calculationCancellation;
        private readonly IBindable<ResultsV2OverlayMode> activeOverlay = new Bindable<ResultsV2OverlayMode>();

        private ResultsLayer backgroundLayer = null!;
        private ResultsLayer pageLayer = null!;
        private ResultsLayer foregroundLayer = null!;
        private Container scrollContent = null!;
        private Box whiteFlash = null!;
        private Container legacyBackContainer = null!;
        private OverlayBackdrop overlayDimmer = null!;
        private Container overlayHost = null!;

        private bool pendingEntranceAnimation;
        private double animationStartTime;
        private ResultsV2OverlayMode displayedOverlay = ResultsV2OverlayMode.None;

        public SkinnableResultsView(bool animateOnLoad = false)
        {
            pendingEntranceAnimation = animateOnLoad;
            readonlyScoreMods = scoreMods;
            RelativeSizeAxes = Axes.Both;
        }

        /// <summary>
        /// The three skinnable layers, from back to front.
        /// </summary>
        public IEnumerable<SkinnableContainer> Layers => new SkinnableContainer[] { backgroundLayer, pageLayer, foregroundLayer };

        /// <summary>
        /// The components of all layers, from back to front.
        /// </summary>
        public IEnumerable<ISerialisableDrawable> Components => Layers.SelectMany(l => l.Components);

        /// <summary>
        /// The scrolling layer's scroll container.
        /// </summary>
        public OsuScrollContainer Scroll { get; private set; } = null!;

        private bool componentsLoaded => Layers.All(l => l.ComponentsLoaded);

        internal Skin? LayoutSkin { get; init; }
        internal bool UseArgonLayout { get; init; }

        [BackgroundDependencyLoader]
        private void load()
        {
            pageLayer = new ResultsLayer(GlobalSkinnableContainers.Results, LayoutSkin, UseArgonLayout)
            {
                RelativeSizeAxes = UseArgonLayout ? Axes.Both : Axes.X,
            };

            InternalChildren =
            [
                backgroundLayer = new ResultsLayer(GlobalSkinnableContainers.ResultsBackground, LayoutSkin, UseArgonLayout)
                {
                    RelativeSizeAxes = Axes.Both,
                },
                Scroll = new OsuScrollContainer
                {
                    RelativeSizeAxes = Axes.Both,
                    ScrollbarVisible = false,
                    // like the, the page stops at its ends. pulled past them, the page a component hangs from could leave the
                    // screen while the component is still on it.
                    ClampExtension = 0,
                    Child = scrollContent = new Container
                    {
                        RelativeSizeAxes = Axes.X,
                        Child = UseArgonLayout
                            ? new DrawSizePreservingFillContainer { TargetDrawSize = new Vector2(1280, 720), Child = pageLayer }
                            : pageLayer,
                    },
                },
                foregroundLayer = new ResultsLayer(GlobalSkinnableContainers.ResultsForeground, LayoutSkin, UseArgonLayout)
                {
                    RelativeSizeAxes = Axes.Both,
                },
                whiteFlash = new Box
                {
                    RelativeSizeAxes = Axes.Both,
                    Colour = Color4.White,
                    Blending = BlendingParameters.Additive,
                    Alpha = 0,
                },
                legacyBackContainer = new DrawSizePreservingFillContainer
                {
                    RelativeSizeAxes = Axes.Both,
                    TargetDrawSize = new Vector2(LegacyRankingLayout.MIN_WIDTH, LegacyRankingLayout.HEIGHT),
                    Strategy = DrawSizePreservationStrategy.Minimum,
                    Alpha = 0,
                    Child = new LegacyBackButton
                    {
                        Anchor = Anchor.BottomLeft,
                        Origin = Anchor.BottomLeft,
                        Action = () => results?.Back(),
                    },
                },
                new PopoverContainer
                {
                    RelativeSizeAxes = Axes.Both,
                    Children =
                    [
                        overlayDimmer = new OverlayBackdrop(() => results?.ToggleOverlay(displayedOverlay))
                        {
                            RelativeSizeAxes = Axes.Both,
                            Colour = Color4.Black.Opacity(0.75f),
                            Alpha = 0,
                        },
                        overlayHost = new Container
                        {
                            RelativeSizeAxes = Axes.Both,
                            Alpha = 0,
                        },
                    ],
                },
            ];

            foreach (var layer in Layers)
                layer.OnComponentsLoaded += onComponentsLoaded;
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            Presentation.BindValueChanged(_ => updateChromeState(), true);

            scoreCopy.BindTo(score);
            scoreCopy.BindValueChanged(_ => onScoreChanged(), true);

            if (results != null)
            {
                activeOverlay.BindTo(results.ActiveOverlay);
                activeOverlay.BindValueChanged(v => updateOverlay(v.NewValue), true);
            }

            if (componentsLoaded)
                onComponentsLoaded(pageLayer);
        }

        protected override void Update()
        {
            base.Update();

            // the page is one screen tall, so that its components anchor to what is on screen before scrolling. the scrollable area
            // reaches down to the lowest component, which may hang below it. (the page's height does not depend on its components,
            // so this does not feed back into itself.)
            float viewport = Scroll.DrawHeight;

            if (UseArgonLayout)
            {
                scrollContent.Height = viewport;
                return;
            }

            float bottom = viewport;

            // ranking-panel) reaches down.
            var onlineRanking = pageLayer.Components.OfType<LegacyRankingOnlineRanking>().FirstOrDefault(r => r.IsShown);

            if (onlineRanking != null)
                bottom = Math.Max(bottom, pageLayer.ToLocalSpace(onlineRanking.ScreenSpaceDrawQuad).AABBFloat.Bottom);
            else
            {
                foreach (var component in pageLayer.Components.OfType<Drawable>())
                {
                    if (component.IsPresent)
                        bottom = Math.Max(bottom, pageLayer.ToLocalSpace(component.ScreenSpaceDrawQuad).AABBFloat.Bottom);
                }
            }

            pageLayer.Height = viewport;
            scrollContent.Height = bottom;

            isScrolledDown.Value = Scroll.Current > scrolled_down_distance;
        }

        private void onComponentsLoaded(Drawable _)
        {
            if (!componentsLoaded)
                return;

            updateChromeState();
            updateScoreAnalysis();

            if (pendingEntranceAnimation)
            {
                pendingEntranceAnimation = false;
                Schedule(StartAnimating);
            }
        }

        private void onScoreChanged()
        {
            updateScoreMods();
            updateScoreAnalysis();

            if (displayedOverlay != ResultsV2OverlayMode.None)
                rebuildOverlayContent(displayedOverlay);
        }

        private void updateScoreAnalysis()
        {
            calculationCancellation?.Cancel();
            calculationCancellation?.Dispose();
            calculationCancellation = null;

            var selectedScore = score.Value;
            starDifficulty.Value = new StarDifficulty(selectedScore?.Beatmap?.StarRating ?? 0, 0);
            calculatedPerformance.Value = null;
            performanceBreakdown.Value = null;

            if (!componentsLoaded || selectedScore?.Beatmap == null || !Components.Any(c => c is ArgonBeatmapInfoPanel or ArgonScoreStatisticsGrid))
                return;

            var snapshot = selectedScore is ScoreInfo localScore ? localScore.DeepClone() : selectedScore;
            var ruleset = snapshot.Ruleset.CreateInstance();
            var mods = snapshot.Mods.Select(mod => mod.ToMod(ruleset)).ToArray();
            var token = (calculationCancellation = new CancellationTokenSource()).Token;
            var difficulty = difficultyCache.GetDifficultyAsync(snapshot.Beatmap!, snapshot.Ruleset, mods, token);
            _ = updateScoreAnalysisAsync(snapshot, difficulty, token);

            async Task updateScoreAnalysisAsync(IScoreInfo scoreSnapshot, Task<StarDifficulty?> difficultyTask, CancellationToken cancellationToken)
            {
                try
                {
                    if (await difficultyTask.ConfigureAwait(false) is not StarDifficulty stars || cancellationToken.IsCancellationRequested)
                        return;

                    Schedule(() =>
                    {
                        if (!cancellationToken.IsCancellationRequested)
                            starDifficulty.Value = stars;
                    });

                    if (scoreSnapshot is not ScoreInfo scoreInfo || stars.DifficultyAttributes == null)
                        return;

                    var calculator = ModSpecificCalculation.CreatePerformanceCalculator(ruleset);
                    if (calculator == null)
                        return;

                    var performance = await calculator.CalculateAsync(scoreInfo, stars.DifficultyAttributes, cancellationToken).ConfigureAwait(false);
                    if (!double.IsFinite(performance.Total) || cancellationToken.IsCancellationRequested)
                        return;

                    Schedule(() =>
                    {
                        if (!cancellationToken.IsCancellationRequested)
                        {
                            calculatedPerformance.Value = performance.Total;

                            if (stars.PerformanceAttributes != null)
                                performanceBreakdown.Value = new PerformanceBreakdown(performance, stars.PerformanceAttributes);
                        }
                    });
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                }
                catch (Exception exception)
                {
                    Logger.Error(exception, "Could not calculate results difficulty or performance.");
                }
            }
        }

        private void updateScoreMods()
        {
            var currentScore = score.Value;

            if (currentScore == null)
            {
                scoreMods.Value = Array.Empty<Mod>();
                return;
            }

            try
            {
                var ruleset = currentScore.Ruleset.CreateInstance();
                scoreMods.Value = currentScore.Mods.Select(m => m.ToMod(ruleset)).ToArray();
            }
            catch
            {
                scoreMods.Value = Array.Empty<Mod>();
            }
        }

        private void updateChromeState()
        {
            HasArgonFooter = componentsLoaded && Components.OfType<ArgonResultsFooter>().Any();
            legacyBackContainer.Alpha = Presentation.Value == ResultsPresentation.Legacy ? 1 : 0;
            ChromeStateChanged?.Invoke();
        }

        /// <summary>
        /// The block of the layout with its own detailed view, if any.
        /// </summary>
        private IResultsDisplay? display => Components.OfType<IResultsDisplay>().FirstOrDefault();

        public void StartAnimating()
        {
            if (!IsLoaded || !componentsLoaded)
            {
                pendingEntranceAnimation = true;
                return;
            }

            pendingEntranceAnimation = false;
            FinishAnimating();

            IsAnimating = true;
            animationStartTime = Time.Current;

            foreach (var layer in Layers)
                layer.StartAnimationSequence();

            if (Components.OfType<LegacyRankingGrade>().FirstOrDefault() is { } grade)
            {
                double flashDelay = Math.Max(0, grade.GradeLandTime - Time.Current);

                whiteFlash.ClearTransforms();
                whiteFlash.Alpha = 0;
                whiteFlash.Delay(flashDelay).FadeTo(0.5f).Then().FadeOut(1400);
            }
        }

        public void FinishAnimating()
        {
            pendingEntranceAnimation = false;
            IsAnimating = false;

            whiteFlash.FinishTransforms(true);
            whiteFlash.Alpha = 0;

            foreach (var layer in Layers)
                layer.FinishAnimationSequence();
        }

        /// <returns>Whether the input may go on to do what it was for.</returns>
        public bool ProgressAnimation()
        {
            if (IsAnimating && Time.Current - animationStartTime < 5000)
            {
                FinishAnimating();
                return false;
            }

            IsAnimating = false;
            return true;
        }

        /// <summary>
        /// Handles the select key.
        /// </summary>
        public void Select()
        {
            if (!ProgressAnimation())
                return;

            if (display?.OnSelect() == true)
                return;

            // Ranking has nothing to open with the select key.
            if (Presentation.Value == ResultsPresentation.Legacy)
                return;

            results?.ToggleOverlay(ResultsV2OverlayMode.MoreStatistics);
        }

        /// <summary>
        /// Goes back one step: closes the open overlay or detailed view.
        /// </summary>
        /// <returns>Whether there was anything to go back from; the screen exits otherwise.</returns>
        public bool Back()
        {
            if (activeOverlay.Value != ResultsV2OverlayMode.None)
            {
                results?.ToggleOverlay(activeOverlay.Value);
                return true;
            }

            if (Presentation.Value == ResultsPresentation.Argon && !ProgressAnimation())
                return true;

            return display?.OnBack() == true;
        }

        internal void StopRankAudio()
        {
            foreach (var rank in Components.OfType<ArgonScoreRankDisplay>())
                rank.StopAudio();
        }

        /// <summary>
        /// Scrolls to the online ranking on the page, when the layout has one showing.
        /// </summary>
        /// <returns>Whether there was one to scroll to.</returns>
        public bool ScrollToOnlineRanking()
        {
            var ranking = pageLayer.Components.OfType<LegacyRankingOnlineRanking>().FirstOrDefault(r => r.IsShown);

            if (ranking == null)
                return false;

            // its top meets the bottom of header.
            float top = scrollContent.ToLocalSpace(ranking.ScreenSpaceDrawQuad).AABBFloat.Top;
            Scroll.ScrollTo(top - Scroll.DrawHeight * (1 - LegacyRankingOnlineRanking.PAGE_FRACTION));
            return true;
        }

        protected override bool OnClick(ClickEvent e)
        {
            if (!ProgressAnimation())
                return true;

            return base.OnClick(e);
        }

        protected override bool OnKeyDown(KeyDownEvent e)
        {
            if (e.Key == Key.Space || e.Key == Key.Enter || e.Key == Key.KeypadEnter)
            {
                if (!ProgressAnimation())
                    return true;
            }

            return base.OnKeyDown(e);
        }

        private void updateOverlay(ResultsV2OverlayMode mode)
        {
            displayedOverlay = mode;

            if (mode == ResultsV2OverlayMode.None)
            {
                overlayDimmer.FadeOut(200, Easing.OutQuint);
                overlayHost.FadeOut(200, Easing.OutQuint);
                return;
            }

            rebuildOverlayContent(mode);
            overlayDimmer.FadeIn(200, Easing.OutQuint);
            overlayHost.FadeIn(200, Easing.OutQuint);
        }

        private void rebuildOverlayContent(ResultsV2OverlayMode mode)
        {
            overlayHost.Clear();

            var scoreInfo = score.Value as ScoreInfo;

            if (mode == ResultsV2OverlayMode.OnlineRanking
                && scoreInfo != null
                && LegacyOnlineRanking.ShouldShowFor(scoreInfo, results, api))
            {
                overlayHost.Child = new DrawSizePreservingFillContainer
                {
                    RelativeSizeAxes = Axes.Both,
                    TargetDrawSize = new Vector2(LegacyRankingLayout.MIN_WIDTH, LegacyRankingLayout.HEIGHT),
                    Strategy = DrawSizePreservationStrategy.Minimum,
                    Child = new Container
                    {
                        RelativeSizeAxes = Axes.Both,
                        Padding = new MarginPadding { Horizontal = 40, Vertical = 30 },
                        Children =
                        [
                            new OsuScrollContainer
                            {
                                RelativeSizeAxes = Axes.Both,
                                Child = new LegacyOnlineRanking(scoreInfo),
                            },
                            new IconButton
                            {
                                Anchor = Anchor.TopRight,
                                Origin = Anchor.TopRight,
                                Icon = FontAwesome.Solid.Times,
                                Scale = new Vector2(1.2f),
                                Action = () => results?.ToggleOverlay(mode),
                            },
                        ],
                    },
                };
                return;
            }

            if (mode == ResultsV2OverlayMode.OnlineRanking)
                mode = ResultsV2OverlayMode.MoreStatistics;

            Drawable? bodyContent = null;

            switch (mode)
            {
                case ResultsV2OverlayMode.Ranking:
                {
                    var scores = (results != null && results.Scores.Count > 0 ? results.Scores.OrderByTotalScore() : scoreInfo != null ? [scoreInfo] : Array.Empty<ScoreInfo>()).ToArray();
                    var flow = new FillFlowContainer
                    {
                        RelativeSizeAxes = Axes.X,
                        AutoSizeAxes = Axes.Y,
                        Direction = FillDirection.Vertical,
                        Spacing = new Vector2(0, 6),
                        Padding = new MarginPadding { Bottom = 20 },
                    };

                    if (scores.Length == 0)
                    {
                        flow.Add(new OsuSpriteText
                        {
                            Anchor = Anchor.TopCentre,
                            Origin = Anchor.TopCentre,
                            Margin = new MarginPadding { Vertical = 30 },
                            Text = LeaderboardStrings.NoRecordsYet,
                            Font = OsuFont.Style.Heading2,
                        });
                    }
                    else
                    {
                        int rank = 0;

                        foreach (var s in scores)
                        {
                            rank++;
                            flow.Add(new BeatmapLeaderboardScore(s, sheared: false)
                            {
                                Rank = s.Position ?? rank,
                                Highlight = api.LocalUser.Value != null && s.UserID == api.LocalUser.Value.OnlineID
                                    ? BeatmapLeaderboardScore.HighlightType.Own
                                    : null,
                                Action = () =>
                                {
                                    results?.ToggleOverlay(mode);
                                    results?.SelectScore(s);
                                },
                            });
                        }
                    }

                    bodyContent = new OsuScrollContainer
                    {
                        RelativeSizeAxes = Axes.Both,
                        Child = flow,
                    };
                    break;
                }

                case ResultsV2OverlayMode.MoreStatistics:
                {
                    if (scoreInfo != null)
                    {
                        bodyContent = new OsuScrollContainer
                        {
                            RelativeSizeAxes = Axes.Both,
                            Child = new StatisticsPanel(embedded: true)
                            {
                                RelativeSizeAxes = Axes.X,
                                AutoSizeAxes = Axes.Y,
                                Score = { Value = scoreInfo },
                                AchievedScore = results?.IsLocalPlay == true ? results.PlayedScore : null,
                                State = { Value = Visibility.Visible },
                            },
                        };
                    }

                    break;
                }

                case ResultsV2OverlayMode.Catalogue:
                {
                    var beatmapInfo = scoreInfo?.BeatmapInfo ?? beatmap.Value.BeatmapInfo;
                    var buttons = new FillFlowContainer
                    {
                        RelativeSizeAxes = Axes.X,
                        AutoSizeAxes = Axes.Y,
                        Direction = FillDirection.Horizontal,
                        Spacing = new Vector2(10),
                    };

                    buttons.Add(new CollectionButton(beatmapInfo));

                    if (scoreInfo != null && replayVideoExporter != null)
                    {
                        bool isAutoplay = scoreInfo.BeatmapInfo != null && scoreInfo.Mods.OfType<ModAutoplay>().Any();

                        if (isAutoplay || scoreInfo.HasOnlineReplay || !string.IsNullOrEmpty(scoreInfo.Hash))
                        {
                            buttons.Add(new ShearedButton
                            {
                                Width = 180,
                                Height = 30,
                                Text = isAutoplay ? VideoRecordingStrings.ExportAutoplay : VideoRecordingStrings.ExportReplay,
                                DarkerColour = colours.Blue3,
                                LighterColour = colours.Blue1,
                                Action = () =>
                                {
                                    if (isAutoplay)
                                        replayVideoExporter.ExportAutoplay(scoreInfo.BeatmapInfo!, scoreInfo.Ruleset, scoreInfo.Mods);
                                    else
                                        replayVideoExporter.Export(scoreInfo);
                                },
                            });
                        }
                    }

                    bodyContent = new OsuScrollContainer
                    {
                        RelativeSizeAxes = Axes.Both,
                        Child = new FillFlowContainer
                        {
                            RelativeSizeAxes = Axes.X,
                            AutoSizeAxes = Axes.Y,
                            Direction = FillDirection.Vertical,
                            Spacing = new Vector2(0, 16),
                            Padding = new MarginPadding { Horizontal = 10, Vertical = 10 },
                            Children =
                            [
                                new RateBeatmapPanel(),
                                buttons,
                                new UserTagControl(beatmapInfo)
                                {
                                    RelativeSizeAxes = Axes.X,
                                    Writable = true,
                                },
                            ],
                        },
                    };
                    break;
                }
            }

            overlayHost.Child = new Container
            {
                RelativeSizeAxes = Axes.Both,
                Padding = new MarginPadding
                {
                    Horizontal = 80,
                    Top = 40,
                    Bottom = 75,
                },
                Child = new Container
                {
                    RelativeSizeAxes = Axes.Both,
                    Masking = true,
                    CornerRadius = 15,
                    Children =
                    [
                        new Box
                        {
                            RelativeSizeAxes = Axes.Both,
                            Colour = Color4Extensions.FromHex(@"181E24").Opacity(0.95f),
                        },
                        new GridContainer
                        {
                            RelativeSizeAxes = Axes.Both,
                            Padding = new MarginPadding(20),
                            RowDimensions =
                            [
                                new Dimension(GridSizeMode.AutoSize),
                                new Dimension(),
                            ],
                            Content = new[]
                            {
                                new Drawable[]
                                {
                                    new Container
                                    {
                                        RelativeSizeAxes = Axes.X,
                                        AutoSizeAxes = Axes.Y,
                                        Margin = new MarginPadding { Bottom = 16 },
                                        Children =
                                        [
                                            new BeatmapInfoPanel(),
                                            new IconButton
                                            {
                                                Anchor = Anchor.TopRight,
                                                Origin = Anchor.TopRight,
                                                Margin = new MarginPadding(8),
                                                Icon = FontAwesome.Solid.Times,
                                                Action = () => results?.ToggleOverlay(mode),
                                            },
                                        ],
                                    },
                                },
                                new[]
                                {
                                    bodyContent ?? Empty(),
                                },
                            },
                        },
                    ],
                },
            };
        }

        protected override void Dispose(bool isDisposing)
        {
            calculationCancellation?.Cancel();
            calculationCancellation?.Dispose();

            foreach (var layer in new[] { backgroundLayer, pageLayer, foregroundLayer })
            {
                if (layer.IsNotNull())
                    layer.OnComponentsLoaded -= onComponentsLoaded;
            }

            base.Dispose(isDisposing);
        }

        /// <summary>
        /// A skinnable layer of the results. Components may be placed outside its bounds (as below the first page of the scrolling layer),
        /// so it is never culled as a whole; each component is still culled by its own bounds.
        /// </summary>
        private partial class ResultsLayer : SkinnableContainer
        {
            private readonly Skin? layoutSkin;
            private readonly GlobalSkinnableContainers target;
            private readonly bool useArgonLayout;

            public ResultsLayer(GlobalSkinnableContainers target, Skin? layoutSkin, bool useArgonLayout)
                : base(new GlobalSkinnableContainerLookup(target))
            {
                this.layoutSkin = layoutSkin;
                this.target = target;
                this.useArgonLayout = useArgonLayout;
            }

            internal override bool IsEditable => layoutSkin == null && !useArgonLayout;

            protected override IReadOnlyDependencyContainer CreateChildDependencies(IReadOnlyDependencyContainer parent)
                => new DependencyIsolationContainer(base.CreateChildDependencies(parent))
                {
                    BlockedTypes =
                    [
                        typeof(Player),
                        typeof(GameplayState),
                        typeof(ScoreProcessor),
                        typeof(HealthProcessor),
                        typeof(DrawableRuleset),
                        typeof(IGameplayClock),
                        typeof(IGameplayLeaderboardProvider),
                    ]
                };

            protected override Container? GetLayout()
            {
                if (useArgonLayout)
                    return target == GlobalSkinnableContainers.Results ? new ArgonResultsLayout() : null;

                return layoutSkin == null ? base.GetLayout() : layoutSkin.GetDrawableComponent(Lookup) as Container;
            }

            protected override void SkinChanged(ISkinSource skin)
            {
                if (!useArgonLayout || !ComponentsLoaded)
                    base.SkinChanged(skin);
            }

            protected override bool ComputeIsMaskedAway(RectangleF maskingBounds) => false;

            // nor is the skin's container holding the components (whose bounds are this layer's): a skin's ranking-panel can reach far
            // below the first page, which leaves the screen as the page scrolls down to the online ranking while the panel is still on it.
            // what is drawn is still clipped to the screen by the scroll container.
            protected override RectangleF ComputeChildMaskingBounds() => new RectangleF(-1e7f, -1e7f, 2e7f, 2e7f);
        }

        private partial class OverlayBackdrop : Box
        {
            private readonly Action closeAction;

            public OverlayBackdrop(Action closeAction)
            {
                this.closeAction = closeAction;
            }

            public override bool ReceivePositionalInputAt(Vector2 screenSpacePos) => Alpha > 0.05f && base.ReceivePositionalInputAt(screenSpacePos);

            protected override bool OnHover(HoverEvent e) => true;

            protected override bool OnMouseDown(MouseDownEvent e) => true;

            protected override bool OnClick(ClickEvent e)
            {
                closeAction();
                return true;
            }
        }
    }
}
