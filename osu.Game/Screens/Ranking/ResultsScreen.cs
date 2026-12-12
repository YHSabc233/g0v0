// Copyright (c) ppy Pty Ltd <contact@ppy.sh> & GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE & LICENCE-OSU file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using osu.Framework.Allocation;
using osu.Framework.Audio;
using osu.Framework.Audio.Sample;
using osu.Framework.Bindables;
using osu.Framework.Extensions.ObjectExtensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Cursor;
using osu.Framework.Input.Bindings;
using osu.Framework.Input.Events;
using osu.Framework.Screens;
using osu.Game.Audio;
using osu.Game.Configuration;
using osu.Game.Database;
using osu.Game.Graphics;
using osu.Game.Input.Bindings;
using osu.Game.Online.API;
using osu.Game.Overlays;
using osu.Game.Scoring;
using osu.Game.Screens.Footer;
using osu.Game.Screens.Play;
using osu.Game.Screens.Ranking.Expanded.Accuracy;
using osu.Game.Screens.Ranking.Statistics;
using osu.Game.Screens.RankingV2;
using osu.Game.Skinning;

namespace osu.Game.Screens.Ranking
{
    [Cached]
    public abstract partial class ResultsScreen : ScreenWithBeatmapBackground, IKeyBindingHandler<GlobalAction>, IResultsScreenV2
    {
        protected const float BACKGROUND_BLUR = 10;

        public override bool DisallowExternalBeatmapRulesetChanges => true;

        public override bool? AllowGlobalTrackControl => true;

        protected override OverlayActivation InitialOverlayActivationMode => OverlayActivation.UserTriggered;

        public readonly Bindable<ScoreInfo?> SelectedScore = new Bindable<ScoreInfo?>();

        /// <summary>
        /// Set only when the leaderboard confirms that the presented score is the local user's best.
        /// </summary>
        public readonly BindableBool IsPersonalBest = new BindableBool();

        /// <summary>
        /// The pre-play personal best by PP on this beatmap. Null when no reliable baseline is available.
        /// </summary>
        public readonly Bindable<ScoreInfo?> ComparisonScore = new Bindable<ScoreInfo?>();

        public readonly ScoreInfo? Score;

        /// <summary>
        /// Whether this screen is laid out by the skin (<see cref="SkinnableResultsView"/>). Otherwise it shows the default layout
        /// (<see cref="ClassicResultsBody"/>), whose parts are available to subclasses.
        /// </summary>
        public virtual bool UsesSkinLayout => false;

        /// <summary>
        /// What the screen presents: the selected style or the skin's layout when <see cref="UsesSkinLayout"/>, otherwise the default layout.
        /// </summary>
        public IBindable<ResultsPresentation> Presentation => presentation;

        // The screen stack can announce a push before this screen has finished loading.
        internal ResultsPresentation GetPresentation(OsuConfigManager config, SkinManager skinManager)
            => IsLoaded ? presentation.Value : resolvePresentation(config.Get<ResultsScreenStyle>(OsuSetting.ResultsScreenStyle), skinManager);

        private ResultsPresentation resolvePresentation(ResultsScreenStyle style, SkinManager skinManager)
        {
            if (!UsesSkinLayout)
                return ResultsPresentation.Default;

            return style switch
            {
                ResultsScreenStyle.Default => ResultsPresentation.Default,
                ResultsScreenStyle.V2 => ResultsPresentation.V2,
                ResultsScreenStyle.Legacy => ResultsPresentation.Legacy,
                _ => skinManager.GetResultsPresentation(),
            };
        }

        private readonly Bindable<ResultsPresentation> presentation = new Bindable<ResultsPresentation>();

        protected ScorePanelList ScorePanelList => classicBody.ScorePanelList;

        protected ClassicResultsBody.VerticalScrollContainer VerticalScrollContent => classicBody.VerticalScrollContent;

        protected StatisticsPanel StatisticsPanel => classicBody.StatisticsPanel;

        [Resolved]
        private Player? player { get; set; }

        private bool skipExitTransition;

        private Task lastFetchTask = Task.CompletedTask;

        private ClassicResultsBody? directBody;
        private SkinnableResultsView? skinnableView;
        private bool hasEntered;

        private ClassicResultsBody classicBody => directBody ?? throw new InvalidOperationException($"{GetType().Name} is laid out by the skin and has no default layout of its own.");

        [Cached(typeof(IBindable<IScoreInfo>))]
        private readonly Bindable<IScoreInfo> currentScoreInfo = new Bindable<IScoreInfo>();

        private readonly BindableList<ScoreInfo> scores = new BindableList<ScoreInfo>();
        private readonly BindableBool allowRetryBindable = new BindableBool();
        private readonly BindableBool allowWatchingReplayBindable = new BindableBool(true);
        private readonly BindableBool hasOnlineRankingBindable = new BindableBool();
        private readonly Bindable<ResultsV2OverlayMode> activeOverlay = new Bindable<ResultsV2OverlayMode>();
        private readonly IBindable<Skin> currentSkin = new Bindable<Skin>();

        private event Action<ScoreInfo>? scorePositionChanged;
        private event Action? scoresFetched;

        [Resolved]
        private OsuGame? game { get; set; }

        [Resolved]
        private ScoreModelDownloader scoreDownloader { get; set; } = null!;

        [Resolved]
        private RealmAccess realmAccess { get; set; } = null!;

        [Resolved]
        private IAPIProvider api { get; set; } = null!;

        [Resolved]
        private SkinManager skins { get; set; } = null!;

        /// <summary>
        /// Whether the user can retry the beatmap from the results screen.
        /// </summary>
        public bool AllowRetry { get; init; }

        /// <summary>
        /// Whether the user can watch the replay of the completed play from the results screen.
        /// </summary>
        public bool AllowWatchingReplay { get; init; } = true;

        /// <summary>
        /// Whether the provided score is for a local user's play.
        /// This will trigger elements like the user's ranking to display.
        /// </summary>
        public bool IsLocalPlay { get; init; }

        /// <summary>
        /// Whether the played score gets the full flair sequence (sound and animation): only when arriving after watching a play that
        /// isn't autoplay.
        /// </summary>
        private bool showFlair => player != null && Score?.User.IsBot == false;

        private Sample? popInSample;

        [Cached]
        private OverlayColourProvider colourProvider = new OverlayColourProvider(OverlayColourScheme.Aquamarine);

        protected ResultsScreen(ScoreInfo? score)
        {
            Score = score;

            SelectedScore.Value = score;

            if (score != null)
            {
                // expose the score to skinnable components right away, as they may complete loading before this screen does.
                currentScoreInfo.Value = score;
                scores.Add(score);
            }
        }

        [BackgroundDependencyLoader]
        private void load(AudioManager audio, OsuConfigManager config)
        {
            allowRetryBindable.Value = player != null && AllowRetry;
            allowWatchingReplayBindable.Value = AllowWatchingReplay;

            popInSample = audio.Samples.Get(@"UI/overlay-pop-in");

            var style = config.Get<ResultsScreenStyle>(OsuSetting.ResultsScreenStyle);
            Skin? layoutSkin = !UsesSkinLayout ? null : style switch
            {
                ResultsScreenStyle.Default => skins.DefaultTrianglesSkin,
                ResultsScreenStyle.V2 => skins.DefaultArgonSkin,
                ResultsScreenStyle.Legacy => skins.DefaultClassicSkin,
                _ => null,
            };

            presentation.Value = resolvePresentation(style, skins);

            InternalChild = new PopoverContainer
            {
                RelativeSizeAxes = Axes.Both,
                Child = UsesSkinLayout
                    ? skinnableView = new SkinnableResultsView(animateOnLoad: player != null && !(player is ReplayPlayer && presentation.Value == ResultsPresentation.Legacy))
                    {
                        Presentation = { BindTarget = presentation },
                        LayoutSkin = layoutSkin,
                    }
                    : directBody = new ClassicResultsBody(this, allowRetryBindable.Value),
            };

            if (Score != null)
            {
                // this is mostly for medal display.
                // we don't want the medal animation to trample on the results screen animation, so we (ab)use `OverlayActivationMode`
                // to give the results screen enough time to play the animation out before the medals can be shown.
                double medalDelay = 0;

                if (presentation.Value is ResultsPresentation.Default or ResultsPresentation.V2)
                {
                    if (showFlair)
                        medalDelay = AccuracyCircle.TOTAL_DURATION + 1000;
                }
                else if (player != null)
                    medalDelay = 4000;

                Scheduler.AddDelayed(() => OverlayActivationMode.Value = OverlayActivation.All, medalDelay);
            }

            bool allowHotkeyRetry = false;

            // for simplicity, only allow this when coming from a replay player where we know the replay is ready to be played.
            //
            // if we show it in all cases, consider the case where a user comes from song select and potentially has to download
            // the replay before it can be played back. it wouldn't flow well with the quick retry in such a case.
            if (AllowWatchingReplay)
                allowHotkeyRetry = player is ReplayPlayer;

            if (player != null && AllowRetry)
                allowHotkeyRetry = true;

            if (allowHotkeyRetry)
            {
                AddInternal(new HotkeyRetryOverlay
                {
                    Action = () =>
                    {
                        if (!this.IsCurrentScreen()) return;

                        restartPlayer();
                    },
                });
            }
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            SelectedScore.BindValueChanged(onSelectedScoreChanged, true);

            if (skinnableView != null)
            {
                skinnableView.ChromeStateChanged += updateChrome;

                if (skinnableView.LayoutSkin == null)
                {
                    currentSkin.BindTo(skins.CurrentSkin);
                    currentSkin.BindValueChanged(_ => updatePresentation());
                    skins.SourceChanged += updatePresentation;
                }

                // everything at once); the other layouts play it at the end of their flair.
                if (player != null && player is not ReplayPlayer && Score != null)
                {
                    if (presentation.Value == ResultsPresentation.Legacy)
                    {
                        if (passedMostSections(Score))
                            Schedule(() => PlayApplause(Score.Rank, stable: true));
                    }
                    else if (presentation.Value == ResultsPresentation.Custom)
                        Schedule(() => PlayApplause(Score.Rank));
                }
            }

            presentation.BindValueChanged(_ => updateChrome(), true);

            fetchScores(null);
        }

        private void updatePresentation() => Scheduler.AddOnce(applyPresentation);

        private void applyPresentation() => presentation.Value = skins.GetResultsPresentation();

        private void onSelectedScoreChanged(ValueChangedEvent<ScoreInfo?> changed)
        {
            if (changed.NewValue is { } score)
            {
                currentScoreInfo.Value = score;
                hasOnlineRankingBindable.Value = LegacyOnlineRanking.ShouldShowFor(score, this, api);
            }
            else
            {
                hasOnlineRankingBindable.Value = false;
            }
        }

        protected void RefreshSelectedScoreInfo()
        {
            if (SelectedScore.Value is { } score)
            {
                currentScoreInfo.Value = score;
                currentScoreInfo.TriggerChange();
                hasOnlineRankingBindable.Value = LegacyOnlineRanking.ShouldShowFor(score, this, api);
            }
        }

        /// <summary>
        /// Shows the change of an already displayed score's leaderboard position.
        /// </summary>
        protected void NotifyScorePositionChanged(ScoreInfo score) => Schedule(() => scorePositionChanged?.Invoke(score));

        private void restartPlayer()
        {
            if (player == null)
                return;

            skipExitTransition = true;
            player.Restart(true);
        }

        private void watchSelectedReplay()
        {
            if (SelectedScore.Value is not { } scoreInfo || !AllowWatchingReplay)
                return;

            long onlineId = scoreInfo.OnlineID;
            long legacyOnlineId = scoreInfo.LegacyOnlineID;
            string hash = scoreInfo.Hash;

            bool isLocal = realmAccess.Run(r => r.All<ScoreInfo>().Any(s =>
                !s.DeletePending
                && ((onlineId > 0 && s.OnlineID == onlineId)
                    || (legacyOnlineId > 0 && s.LegacyOnlineID == legacyOnlineId)
                    || (!string.IsNullOrEmpty(hash) && s.Hash == hash))));

            if (isLocal)
                game?.PresentScore(scoreInfo, ScorePresentType.Gameplay);
            else if (scoreInfo.HasOnlineReplay)
                scoreDownloader.Download(scoreInfo);
        }

        /// <summary>
        /// Brings the screen's surroundings (footer, background) in line with what it presents.
        /// </summary>
        private void updateChrome()
        {
            bool showsGlobalBackButton;

            switch (presentation.Value)
            {
                case ResultsPresentation.V2:
                case ResultsPresentation.Legacy:
                    showsGlobalBackButton = false;
                    break;

                case ResultsPresentation.Custom:
                    // the argon footer takes the global footer over itself.
                    if (skinnableView?.HasArgonFooter == true)
                        return;

                    showsGlobalBackButton = true;
                    break;

                default:
                    showsGlobalBackButton = true;
                    break;
            }

            SetFooterContent(ScreenFooterContent.Legacy(showBackButton: showsGlobalBackButton));

            if (hasEntered && this.IsCurrentScreen())
                ApplyToBackground(b => b.BlurAmount.Value = backgroundBlur);
        }

        private float backgroundBlur => presentation.Value is ResultsPresentation.Default or ResultsPresentation.Legacy ? BACKGROUND_BLUR : 0;

        #region Applause

        private PoolableSkinnableSample? rankApplauseSound;

        /// <summary>
        /// The skin sample lookup names for the applause played for <paramref name="rank"/>, in priority order (each skin in the chain tries all of them).
        /// </summary>
        /// <remarks>
        /// <list type="number">
        /// <item>applause-{d,c,b,a,s}: grade-specific applause a skin can provide (not part of format), so it takes priority over the skin's generic one.</item>
        /// <item>applause: single applause sample, used here for B or better.</item>
        /// <item><c>Results/applause-{grade}</c>: the default grade-specific sample (skins may also provide it at this path).</item>
        /// </list>
        /// </remarks>
        public static string[] GetApplauseLookupNames(ScoreRank rank)
        {
            string grade = rank switch
            {
                ScoreRank.C => @"c",
                ScoreRank.B => @"b",
                ScoreRank.A => @"a",
                ScoreRank.S or ScoreRank.SH or ScoreRank.X or ScoreRank.XH => @"s",
                _ => @"d",
            };

            var names = new List<string> { $@"applause-{grade}" };

            if (rank >= ScoreRank.B)
                names.Add(@"applause");

            names.Add($@"Results/applause-{grade}");
            return names.ToArray();
        }

        /// <summary>
        /// Condition for its applause (ranking initialisation): more sections passed than failed. A section is passed when health
        /// </summary>
        private bool passedMostSections(ScoreInfo score)
        {
            var graph = score.HealthGraph;

            // without a recorded health graph, there is nothing to tell the sections apart by.
            if (graph.Count == 0)
                return score.Passed;

            var beatmap = Beatmap.Value.Beatmap;
            double firstObjectTime = beatmap.HitObjects.FirstOrDefault()?.StartTime ?? double.MinValue;
            double endTime = graph[^1].Time;

            double healthAt(double time)
            {
                double health = graph[0].Health;

                foreach (var value in graph)
                {
                    if (value.Time > time)
                        break;

                    health = value.Health;
                }

                return health;
            }

            int passed = 0;
            int failed = 0;

            foreach (var period in beatmap.Breaks.Where(b => b.Duration > 2880 && b.StartTime > firstObjectTime && b.StartTime <= endTime))
            {
                if (healthAt(period.StartTime) >= 0.5)
                    passed++;
                else
                    failed++;
            }

            if (graph[^1].Health >= 0.5)
                passed++;
            else
                failed++;

            return passed > failed;
        }

        /// <param name="rank">The grade of the play.</param>
        /// <param name="stable">Whether this is applause, which looks up the skin's applause first, whatever the grade.</param>
        public void PlayApplause(ScoreRank rank, bool stable = false)
        {
            const double applause_volume = 0.8f;

            if (!this.IsCurrentScreen())
                return;

            // the previous sound is still a child of this screen, so it must leave the hierarchy before it is disposed
            // (disposing it in place would leave a disposed drawable in the list, throwing on the next update).
            rankApplauseSound?.Expire();

            string[] lookupNames = stable ? GetApplauseLookupNames(rank).Prepend(@"applause").Distinct().ToArray() : GetApplauseLookupNames(rank);

            LoadComponentAsync(rankApplauseSound = new PoolableSkinnableSample(new SampleInfo(lookupNames)), s =>
            {
                if (!this.IsCurrentScreen() || s != rankApplauseSound)
                    return;

                AddInternal(rankApplauseSound);

                rankApplauseSound.VolumeTo(applause_volume);
                rankApplauseSound.Play();
            });
        }

        #endregion

        /// <summary>
        /// Fetches the next page of scores in the given direction.
        /// </summary>
        /// <param name="direction">The direction, or <c>null</c> to fetch any scores.</param>
        private void fetchScores(int? direction)
        {
            Debug.Assert(direction == null || direction == -1 || direction == 1);

            if (!lastFetchTask.IsCompleted)
                return;

            lastFetchTask = Task.Run(async () =>
            {
                ScoreInfo[] fetched;

                switch (direction)
                {
                    default:
                        fetched = await FetchScores().ConfigureAwait(false);
                        break;

                    case -1:
                    case 1:
                        fetched = await FetchNextPage(direction.Value).ConfigureAwait(false);
                        break;
                }

                await addScores(fetched).ConfigureAwait(false);
            });
        }

        /// <summary>
        /// Performs a fetch/refresh of scores to be displayed.
        /// </summary>
        protected virtual Task<ScoreInfo[]> FetchScores() => Task.FromResult<ScoreInfo[]>([]);

        /// <summary>
        /// Performs a fetch of the next page of scores. This is invoked every frame while the default layout's score panels are
        /// scrolled to either end.
        /// </summary>
        /// <param name="direction">The fetch direction. -1 to fetch scores greater than the current start of the list, and 1 to fetch scores lower than the current end of the list.</param>
        protected virtual Task<ScoreInfo[]> FetchNextPage(int direction) => Task.FromResult<ScoreInfo[]>([]);

        private Task addScores(ScoreInfo[] fetched)
        {
            var tcs = new TaskCompletionSource();

            Schedule(() =>
            {
                scores.AddRange(fetched);

                // allow a frame for scroll container to adjust its dimensions with the added scores before fetching again.
                Schedule(tcs.SetResult);

                scoresFetched?.Invoke();

                OnScoresAdded(fetched);
            });

            return tcs.Task;
        }

        /// <summary>
        /// Invoked after online scores are fetched and added to the list.
        /// </summary>
        /// <param name="scores">The scores that were added.</param>
        protected virtual void OnScoresAdded(ScoreInfo[] scores)
        {
        }

        public override void OnEntering(ScreenTransitionEvent e)
        {
            base.OnEntering(e);
            hasEntered = true;

            ApplyToBackground(b =>
            {
                b.BlurAmount.Value = backgroundBlur;
                b.FadeColour(OsuColour.Gray(0.5f), 250);
            });

            popInSample?.Play();
        }

        public override bool OnExiting(ScreenExitEvent e)
        {
            if (base.OnExiting(e))
                return true;

            // This is a stop-gap safety against components holding references to gameplay after exiting the gameplay flow.
            // Right now, HitEvents are only used up to the results screen. If this changes in the future we need to remove
            // HitObject references from HitEvent.
            Score?.HitEvents.Clear();

            if (!skipExitTransition)
                this.FadeOut(100);

            rankApplauseSound?.Stop();
            return false;
        }

        public override bool OnBackButton()
        {
            if (skinnableView != null)
                return skinnableView.Back();

            return directBody?.OnBack() == true;
        }

        public bool OnPressed(KeyBindingPressEvent<GlobalAction> e)
        {
            if (e.Repeat)
                return false;

            switch (e.Action)
            {
                case GlobalAction.QuickExit:
                    if (this.IsCurrentScreen())
                    {
                        this.Exit();
                        return true;
                    }

                    break;

                case GlobalAction.Select:
                    if (skinnableView != null)
                        skinnableView.Select();
                    else
                        directBody?.OnSelect();

                    return true;
            }

            return false;
        }

        public void OnReleased(KeyBindingReleaseEvent<GlobalAction> e)
        {
        }

        protected override void Dispose(bool isDisposing)
        {
            base.Dispose(isDisposing);

            if (skins.IsNotNull())
                skins.SourceChanged -= updatePresentation;
        }

        #region IResultsScreenV2

        Bindable<ScreenFooterContent?> IResultsScreenV2.FooterContent => FooterContent;

        ScoreInfo? IResultsScreenV2.PlayedScore => Score;

        bool IResultsScreenV2.IsLocalPlay => IsLocalPlay;

        bool IResultsScreenV2.ShowFlair => showFlair;

        IBindable<ScoreInfo?> IResultsScreenV2.SelectedScore => SelectedScore;

        IBindableList<ScoreInfo> IResultsScreenV2.Scores => scores;

        IBindable<bool> IResultsScreenV2.AllowRetry => allowRetryBindable;

        IBindable<bool> IResultsScreenV2.AllowWatchingReplay => allowWatchingReplayBindable;

        IBindable<bool> IResultsScreenV2.IsPersonalBest => IsPersonalBest;

        IBindable<ScoreInfo?> IResultsScreenV2.ComparisonScore => ComparisonScore;

        IBindable<bool> IResultsScreenV2.HasOnlineRanking => hasOnlineRankingBindable;

        IBindable<ResultsV2OverlayMode> IResultsScreenV2.ActiveOverlay => activeOverlay;

        event Action<ScoreInfo>? IResultsScreenV2.ScorePositionChanged
        {
            add => scorePositionChanged += value;
            remove => scorePositionChanged -= value;
        }

        event Action? IResultsScreenV2.ScoresFetched
        {
            add => scoresFetched += value;
            remove => scoresFetched -= value;
        }

        void IResultsScreenV2.SelectScore(ScoreInfo score) => SelectedScore.Value = score;

        void IResultsScreenV2.RequestMoreScores(int direction) => fetchScores(direction);

        void IResultsScreenV2.SetBackgroundDimmed(bool dimmed)
        {
            if (dimmed)
                ApplyToBackground(b => b.FadeColour(OsuColour.Gray(0.4f), 400, Easing.OutQuint));
            else
                ApplyToBackground(b => b.FadeColour(OsuColour.Gray(0.5f), 250, Easing.OutQuint));
        }

        void IResultsScreenV2.Back()
        {
            if (!OnBackButton())
                this.Exit();
        }

        void IResultsScreenV2.Retry()
        {
            if (AllowRetry)
                restartPlayer();
        }

        void IResultsScreenV2.WatchReplay() => watchSelectedReplay();

        void IResultsScreenV2.ToggleOverlay(ResultsV2OverlayMode mode)
        {
            // the layout's own online ranking, when it has one on the page, is scrolled to instead.
            if (mode == ResultsV2OverlayMode.OnlineRanking && activeOverlay.Value != mode && skinnableView?.ScrollToOnlineRanking() == true)
                return;

            activeOverlay.Value = activeOverlay.Value == mode ? ResultsV2OverlayMode.None : mode;
        }

        bool IResultsScreenV2.ProgressAnimation() => skinnableView?.ProgressAnimation() ?? true;

        #endregion
    }
}
