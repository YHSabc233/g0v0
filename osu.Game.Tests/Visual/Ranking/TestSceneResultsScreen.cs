// Copyright (c) ppy Pty Ltd <contact@ppy.sh> & GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE & LICENCE-OSU file in the repository root for full licence text.

#nullable disable

using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Screens;
using osu.Framework.Testing;
using osu.Framework.Utils;
using osu.Game.Beatmaps;
using osu.Game.Configuration;
using osu.Game.Database;
using osu.Game.Graphics.Sprites;
using osu.Game.Graphics.UserInterface;
using osu.Game.Online;
using osu.Game.Online.API;
using osu.Game.Online.API.Requests;
using osu.Game.Online.API.Requests.Responses;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Difficulty;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Osu;
using osu.Game.Rulesets.Osu.Mods;
using osu.Game.Rulesets.Scoring;
using osu.Game.Scoring;
using osu.Game.Screens;
using osu.Game.Screens.Footer;
using osu.Game.Screens.Play;
using osu.Game.Screens.Ranking;
using osu.Game.Screens.Ranking.Expanded.Accuracy;
using osu.Game.Screens.Ranking.Expanded.Statistics;
using osu.Game.Screens.Ranking.Statistics;
using osu.Game.Screens.RankingV2;
using osu.Game.Screens.RankingV2.Argon;
using osu.Game.Screens.RankingV2.Legacy;
using osu.Game.Screens.Select;
using osu.Game.Skinning;
using osu.Game.Skinning.Components;
using osu.Game.Skinning.Select;
using osu.Game.Tests.Resources;
using osu.Game.Users;
using osuTK;
using osuTK.Input;
using Realms;

namespace osu.Game.Tests.Visual.Ranking
{
    [TestFixture]
    public partial class TestSceneResultsScreen : OsuManualInputManagerTestScene
    {
        [Resolved]
        private BeatmapManager beatmaps { get; set; }

        [Resolved]
        private RealmAccess realm { get; set; }

        [Resolved]
        private SkinManager skins { get; set; }

        [Resolved]
        private OsuConfigManager config { get; set; }

        private DummyAPIAccess dummyAPI => (DummyAPIAccess)API;

        private BeatmapInfo beatmap;

        private TestResultsContainer resultsContainer;

        protected override void LoadComplete()
        {
            base.LoadComplete();

            realm.Run(r =>
            {
                var beatmapInfo = r.All<BeatmapInfo>()
                                   .Filter($"{nameof(BeatmapInfo.Ruleset)}.{nameof(RulesetInfo.OnlineID)} = $0 AND {nameof(BeatmapInfo.StatusInt)} = 1", 0)
                                   .FirstOrDefault();

                if (beatmapInfo != null)
                    Beatmap.Value = beatmaps.GetWorkingBeatmap(beatmapInfo);
            });

            // scheduling is needed as scaling the content immediately causes the entire scene to shake badly, for some odd reason.
            AddSliderStep("scale", 0.5f, 1.6f, 1f, v => Schedule(() =>
            {
                Content.Scale = new Vector2(v);
                Content.Size = new Vector2(1f / v);
            }));
        }

        [SetUpSteps]
        public void SetUpSteps()
        {
            // the triangles skin lays the results out in the default layout (argon: the large score and rank ring, legacy skins: ).
            AddStep("use default results layout", () => skins.CurrentSkinInfo.Value = TrianglesSkin.CreateInfo().ToLiveUnmanaged());
        }

        [TearDownSteps]
        public void TearDownSteps()
        {
            AddStep("restore skin", () => skins.CurrentSkinInfo.SetDefault());
            AddStep("restore results style", () => config.SetValue(OsuSetting.ResultsScreenStyle, ResultsScreenStyle.FollowSkin));
        }

        [TestCase(ResultsScreenStyle.Default, ResultsPresentation.Default, typeof(DefaultResultsDisplay))]
        [TestCase(ResultsScreenStyle.V2, ResultsPresentation.V2, typeof(V2ResultsDisplay))]
        [TestCase(ResultsScreenStyle.Legacy, ResultsPresentation.Legacy, typeof(LegacyRankingPanel))]
        [TestCase(ResultsScreenStyle.Argon, ResultsPresentation.Argon, typeof(ArgonScoreRankDisplay))]
        public void TestSelectedStyleOverridesSkin(ResultsScreenStyle style, ResultsPresentation presentation, Type component)
        {
            TestResultsScreen screen = null;
            AddStep("choose a different skin", () => skins.CurrentSkinInfo.Value = style == ResultsScreenStyle.Default
                ? ArgonSkin.CreateInfo().ToLiveUnmanaged()
                : TrianglesSkin.CreateInfo().ToLiveUnmanaged());
            AddStep("choose results style", () => config.SetValue(OsuSetting.ResultsScreenStyle, style));
            AddStep("open results", () => Child = resultsContainer = new TestResultsContainer(screen = createResultsScreen()));
            AddUntilStep("selected layout is loaded", () => view(screen)?.Components.Any(component.IsInstanceOfType) == true);
            AddAssert("selected presentation", () => screen.Presentation.Value == presentation);
            AddAssert("override layers are not editable", () => view(screen).Layers.All(layer => !layer.IsEditable));
        }

        [Test]
        public void TestPresentationFollowsSkin()
        {
            AddAssert("triangles: default", () => skins.GetResultsPresentation(), () => Is.EqualTo(ResultsPresentation.Default));
            AddStep("use argon skin", () => skins.CurrentSkinInfo.Value = ArgonSkin.CreateInfo().ToLiveUnmanaged());
            AddAssert("argon: v2", () => skins.GetResultsPresentation(), () => Is.EqualTo(ResultsPresentation.V2));
            AddStep("use classic skin", () => skins.CurrentSkinInfo.Value = skins.DefaultClassicSkin.SkinInfo);
            AddAssert("legacy skin: legacy", () => skins.GetResultsPresentation(), () => Is.EqualTo(ResultsPresentation.Legacy));
            AddAssert("argon components alone: custom", () => ResultsPresentationExtensions.Classify([typeof(ArgonBeatmapInfoPanel), typeof(ArgonResultsFooter)]),
                () => Is.EqualTo(ResultsPresentation.Custom));
        }

        [Test]
        public void TestArgonExtendedViews()
        {
            TestResultsScreen screen = null;
            AddStep("choose Argon results", () => config.SetValue(OsuSetting.ResultsScreenStyle, ResultsScreenStyle.Argon));
            AddStep("open results", () => Child = resultsContainer = new TestResultsContainer(screen = createResultsScreen()));
            AddUntilStep("Argon footer loaded", () => view(screen)?.HasArgonFooter == true);
            ScreenFooterButton[] buttons = null;
            AddStep("create footer buttons", () => buttons = screen.FooterContent.Value.LeftButtons().ToArray());

            int index = 0;
            foreach (var mode in new[] { ResultsV2OverlayMode.Ranking, ResultsV2OverlayMode.MoreStatistics, ResultsV2OverlayMode.Catalogue })
            {
                int buttonIndex = index++;
                AddStep($"open {mode}", () => buttons[buttonIndex].TriggerClick());
                AddAssert($"{mode} is active", () => ((IResultsScreenV2)screen).ActiveOverlay.Value == mode);
                AddAssert("back closes overlay", () => screen.OnBackButton() && ((IResultsScreenV2)screen).ActiveOverlay.Value == ResultsV2OverlayMode.None);
            }
        }

        [Test]
        public void TestLegacyResults()
        {
            TestResultsScreen screen = null;
            AddStep("use classic skin", () => skins.CurrentSkinInfo.Value = skins.DefaultClassicSkin.SkinInfo);
            AddStep("load legacy results", () => Child = resultsContainer = new TestResultsContainer(screen = createResultsScreen()));
            AddUntilStep("legacy panel loaded", () => this.ChildrenOfType<LegacyRankingPanel>().Any(p => p.IsLoaded));
            AddAssert("legacy presentation", () => screen.Presentation.Value, () => Is.EqualTo(ResultsPresentation.Legacy));
            AddAssert("no default layout", () => !screen.ChildrenOfType<ScorePanelList>().Any());
            AddAssert("header does not scroll", () => view(screen).Layers.Last().Components.OfType<ScoreAttributeText>().Any());
            AddAssert("rays do not scroll", () => view(screen).Layers.First().Components.OfType<LegacyRankingBackgroundOverlay>().Any());
            AddStep("finish entrance", () => view(screen).FinishAnimating());
            AddAssert("select opens nothing", () =>
            {
                view(screen).Select();
                return ((IResultsScreenV2)screen).ActiveOverlay.Value == ResultsV2OverlayMode.None;
            });
            AddAssert("legacy back exits at top", () => !screen.OnBackButton());
        }

        [Test]
        public void TestLegacyReplaySlotAndHeader()
        {
            AddStep("use classic skin", () => skins.CurrentSkinInfo.Value = skins.DefaultClassicSkin.SkinInfo);
            AddStep("load results without a player", () =>
            {
                var score = TestResources.CreateTestScoreInfo();
                score.HasOnlineReplay = true;

                var stack = new OsuScreenStack { RelativeSizeAxes = Axes.Both };
                Child = stack;
                stack.Push(createResultsScreen(score));
            });
            AddUntilStep("legacy panel loaded", () => this.ChildrenOfType<LegacyRankingPanel>().Any(p => p.IsLoaded));
            AddAssert("retry hidden", () => !this.ChildrenOfType<LegacyRankingRetryButton>().Single().IsShown);
            AddUntilStep("replay in retry's slot", () =>
            {
                var retry = this.ChildrenOfType<LegacyRankingRetryButton>().Single();
                var replay = this.ChildrenOfType<LegacyRankingWatchReplayButton>().Single();
                return Precision.AlmostEquals(replay.ChildrenOfType<Sprite>().First().ScreenSpaceDrawQuad.Centre.Y, retry.ScreenSpaceDrawQuad.Centre.Y, 1);
            });
            // Header pTexts have no shadow.
            AddAssert("header text without shadow", () => this.ChildrenOfType<ScoreAttributeText>().All(t => !t.TextShadow.Value));
        }

        [Test]
        public void TestLegacyProgress()
        {
            TestResultsScreen screen = null;
            AddStep("use classic skin", () => skins.CurrentSkinInfo.Value = skins.DefaultClassicSkin.SkinInfo);
            AddStep("load legacy results", () => Child = resultsContainer = new TestResultsContainer(screen = createResultsScreen()));
            AddUntilStep("legacy panel loaded", () => this.ChildrenOfType<LegacyRankingPanel>().Any(p => p.IsLoaded));
            AddStep("restart entrance", () => view(screen).StartAnimating());
            AddAssert("animating", () => view(screen).IsAnimating);
            // Ranking.Progress: in the first five seconds the first click only shows everything; the next one goes through.
            AddAssert("first progress only finishes the entrance", () => !view(screen).ProgressAnimation() && !view(screen).IsAnimating);
            AddAssert("second progress goes through", () => view(screen).ProgressAnimation());
        }

        [Test]
        public void TestLiveSkinChange()
        {
            TestResultsScreen screen = null;
            loadResultsScreen(() => screen = createResultsScreen());

            AddStep("switch to a legacy skin", () => skins.CurrentSkinInfo.Value = skins.DefaultClassicSkin.SkinInfo);
            AddUntilStep("legacy panel loaded", () => screen.ChildrenOfType<LegacyRankingPanel>().Any(p => p.IsLoaded && p.IsPresent));
            AddUntilStep("legacy presentation", () => screen.Presentation.Value == ResultsPresentation.Legacy);
            AddAssert("default layout gone", () => !screen.ChildrenOfType<ScorePanelList>().Any());

            AddStep("switch to argon", () => skins.CurrentSkinInfo.Value = ArgonSkin.CreateInfo().ToLiveUnmanaged());
            AddUntilStep("v2 panel shown", () => screen.ChildrenOfType<V2ResultsPanel>().Any(p => p.IsLoaded && p.IsPresent));
            AddUntilStep("v2 presentation", () => screen.Presentation.Value == ResultsPresentation.V2);

            AddStep("switch to triangles", () => skins.CurrentSkinInfo.Value = TrianglesSkin.CreateInfo().ToLiveUnmanaged());
            AddUntilStep("default layout restored", () => screen.ChildrenOfType<ScorePanelList>().Any(l => l.IsLoaded && l.IsPresent));
            AddUntilStep("default presentation", () => screen.Presentation.Value == ResultsPresentation.Default);
        }

        /// <summary>
        /// Shows a full combo with mods on the legacy results screen, with the legacy skin folder named by <c>G0V0_PREVIEW_SKIN</c>
        /// (or the classic skin without it), once its entrance has played out.
        /// </summary>
        [Test]
        public void TestLegacyResultsWithSkin()
        {
            string directory = Environment.GetEnvironmentVariable(@"G0V0_PREVIEW_SKIN");

            AddStep("switch skin", () => skins.CurrentSkinInfo.Value = string.IsNullOrEmpty(directory)
                ? skins.DefaultClassicSkin.SkinInfo
                : skins.Import(new ImportTask(directory)).GetResultSafely());
            AddStep("load legacy results", () =>
            {
                var score = TestResources.CreateTestScoreInfo();
                score.Statistics[HitResult.Miss] = 0;
                score.Statistics.Remove(HitResult.LargeTickMiss);
                score.Rank = ScoreRank.S;
                score.Mods = new Mod[] { new OsuModHidden(), new OsuModHardRock() };
                Child = resultsContainer = new TestResultsContainer(createResultsScreen(score));
            });
            double loadedTime = 0;
            AddUntilStep("legacy panel loaded", () => this.ChildrenOfType<LegacyRankingPanel>().Any(p => p.IsLoaded));
            AddStep("note time", () => loadedTime = Time.Current);
            AddUntilStep("let the entrance play out", () => Time.Current - loadedTime > 7500);
        }

        /// <summary>
        /// Shows online ranking page below the legacy results for the local user's play, once its submission has updated their
        /// statistics.
        /// </summary>
        [Test]
        public void TestLegacyOnlineRankingPage()
        {
            TestResultsScreen screen = null;
            ScoreInfo score = null;
            string directory = Environment.GetEnvironmentVariable(@"G0V0_PREVIEW_SKIN");

            AddStep("switch skin", () => skins.CurrentSkinInfo.Value = string.IsNullOrEmpty(directory)
                ? skins.DefaultClassicSkin.SkinInfo
                : skins.Import(new ImportTask(directory)).GetResultSafely());
            AddStep("load legacy results", () =>
            {
                score = TestResources.CreateTestScoreInfo();
                score.User = API.LocalUser.Value;
                score.OnlineID = 1234;
                score.BeatmapInfo!.Status = BeatmapOnlineStatus.Ranked;
                score.BeatmapInfo.OnlineID = Math.Max(1, score.BeatmapInfo.OnlineID);

                dummyAPI.AddHandler(request =>
                {
                    if (request is not GetScoresRequest getScores)
                        return false;

                    var best = SoloScoreInfo.ForSubmission(score);
                    best.ID = (ulong)score.OnlineID;

                    getScores.TriggerSuccess(new APIScoresCollection
                    {
                        Scores = [],
                        UserScore = new APIScoreWithPosition { Score = best, Position = 42 },
                    });
                    return true;
                });

                Child = resultsContainer = new TestResultsContainer(screen = createResultsScreen(score));
            });
            AddStep("user statistics before the play", () => resultsContainer.StatisticsProvider.Set(statistics_before, score.Ruleset));
            AddUntilStep("online ranking loaded", () => this.ChildrenOfType<LegacyOnlineRanking>().Any(p => p.IsLoaded && p.Height > 0));
            AddStep("finish entrance", () => view(screen).FinishAnimating());
            Vector2 raysPosition = default;
            // skin components load asynchronously, so the background layer may still be loading after the ranking.
            AddUntilStep("background rays loaded", () => this.ChildrenOfType<LegacyRankingBackgroundOverlay>().SingleOrDefault()?.IsLoaded == true);
            AddStep("note background rays position", () => raysPosition = backgroundRays().ScreenSpaceDrawQuad.Centre);
            AddStep("press the online ranking button", () => this.ChildrenOfType<LegacyOnlineRankingButton>().Single().ChildrenOfType<LegacyDialogButton>().Single().TriggerClick());
            AddAssert("no overlay opened", () => ((IResultsScreenV2)screen).ActiveOverlay.Value == ResultsV2OverlayMode.None);
            AddUntilStep("scrolled to it", () => view(screen).IsScrolledDown.Value);
            AddUntilStep("its top meets the header", () =>
            {
                var ranking = this.ChildrenOfType<LegacyOnlineRanking>().Single();
                var scroll = view(screen).Scroll;
                float top = scroll.ToLocalSpace(ranking.ScreenSpaceDrawQuad.TopLeft).Y;
                return Precision.AlmostEquals(top, scroll.DrawHeight * (1 - LegacyRankingOnlineRanking.PAGE_FRACTION), 1);
            });
            AddUntilStep("online ranking button hidden", () => !this.ChildrenOfType<LegacyOnlineRankingButton>().Single().IsPresent);
            AddAssert("background rays did not scroll", () => Vector2.Distance(backgroundRays().ScreenSpaceDrawQuad.Centre, raysPosition) < 0.5f);
            AddAssert("background rays still drawn", () => backgroundRays().IsPresent && backgroundRays().Parent!.IsPresent);
            // down, the page it hangs from is mostly off screen, but must not be culled along with what hangs below it. (the panel itself is
            // culled by its own bounds.)
            Action<Drawable> holdOverscroll = null;
            AddStep("try pulling past the end", () =>
            {
                var scroll = view(screen).Scroll;
                scroll.OnUpdate += holdOverscroll = _ => scroll.ScrollTo(scroll.ScrollableExtent + 400, false);
            });
            AddWaitStep("let culling settle", 2);
            AddAssert("page holding the ranking panel not culled", () =>
            {
                var maskedAway = typeof(Drawable).GetProperty(@"IsMaskedAway", BindingFlags.Instance | BindingFlags.NonPublic)!;
                var scroll = view(screen).Scroll;

                for (Drawable d = this.ChildrenOfType<LegacyRankingPanel>().Single().Parent!; d != scroll; d = d.Parent!)
                {
                    if ((bool)maskedAway.GetValue(d)!)
                        return false;
                }

                return true;
            });
            AddStep("scroll back to the end", () =>
            {
                var scroll = view(screen).Scroll;
                scroll.OnUpdate -= holdOverscroll;
                scroll.ScrollToEnd(false);
            });
            AddWaitStep("show loading", 3);
            AddStep("submission updates statistics", () =>
            {
                this.ChildrenOfType<LegacyOnlineRanking>().Single().ShowStatisticsUpdate(new ScoreBasedUserStatisticsUpdate(score, statistics_before, statistics_after));
                // the profile card shows change animation (rank, ranked score and accuracy).
                resultsContainer.StatisticsProvider.Set(statistics_after, score.Ruleset);
            });
            AddUntilStep("rank change rises on the profile card", () => this.ChildrenOfType<LegacyFooterUser>().Single().ChildrenOfType<OsuSpriteText>().Any(t => t.Text.ToString() == "+44"));
            double shownTime = 0;
            AddStep("note time", () => shownTime = Time.Current);
            AddUntilStep("let the chart sweep in", () => Time.Current - shownTime > 2500);
            AddStep("scroll back to the top", () => view(screen).Scroll.ScrollToStart(false));
            AddUntilStep("online ranking button back", () => this.ChildrenOfType<LegacyOnlineRankingButton>().Single().IsPresent);
            AddStep("scroll down again", () => view(screen).Scroll.ScrollToEnd(false));
            // Esc and back button leave straight away, wherever the page is scrolled.
            AddAssert("back exits from the online ranking", () => !screen.OnBackButton());
        }

        [Test]
        public void TestFullyPopulated()
        {
            TestResultsScreen screen = null;
            ScoreInfo score = null;

            AddStep("set up network requests", () =>
            {
                dummyAPI.AddHandler(request =>
                {
                    switch (request)
                    {
                        case ListTagsRequest listTagsRequest:
                        {
                            Scheduler.AddDelayed(() => listTagsRequest.TriggerSuccess(new APITagCollection
                            {
                                Tags =
                                [
                                    new APITag { Id = 0, Name = "uncategorised tag", Description = "This probably isn't real but could be and should be handled.", },
                                    new APITag { Id = 1, Name = "song representation/simple", Description = "Accessible and straightforward map design.", },
                                    new APITag
                                    {
                                        Id = 2, Name = "style/clean",
                                        Description = "Visually uncluttered and organised patterns, often involving few overlaps and equal visual spacing between objects.",
                                    },
                                    new APITag
                                    {
                                        Id = 3, Name = "aim/aim control", Description = "Patterns with velocity or direction changes which strongly go against a player's natural movement pattern.",
                                    },
                                    new APITag { Id = 4, Name = "tap/bursts", Description = "Patterns requiring continuous movement and alternating, typically 9 notes or less.", },
                                    new APITag { Id = 5, Name = "style/long tag number 5", Description = "More tags for the sake of tags" },
                                    new APITag { Id = 6, Name = "style/long tag number 6", Description = "More tags for the sake of tags" },
                                    new APITag { Id = 7, Name = "style/long tag number 7", Description = "More tags for the sake of tags" },
                                    new APITag { Id = 8, Name = "style/long tag number 8", Description = "More tags for the sake of tags" },
                                    new APITag
                                    {
                                        Id = 23,
                                        Name = "aim/aim control",
                                        Description = "Patterns with velocity or direction changes which strongly go against a player's natural movement pattern."
                                    }
                                ]
                            }), 500);
                            return true;
                        }

                        case GetBeatmapSetRequest getBeatmapSetRequest:
                        {
                            // a request left over from the previous test can arrive before this test's beatmap is known.
                            if (beatmap == null)
                                return false;

                            var beatmapSet = CreateAPIBeatmapSet(beatmap);
                            beatmapSet.Beatmaps.Single().TopTags =
                            [
                                new APIBeatmapTag { TagId = 3, VoteCount = 8 },
                                new APIBeatmapTag { TagId = 2, VoteCount = 5 },
                                new APIBeatmapTag { TagId = 0, VoteCount = 4 },
                                new APIBeatmapTag { TagId = 1, VoteCount = 4 },
                                new APIBeatmapTag { TagId = 4, VoteCount = 4 },
                                new APIBeatmapTag { TagId = 5, VoteCount = 4 },
                                new APIBeatmapTag { TagId = 6, VoteCount = 3 },
                                new APIBeatmapTag { TagId = 7, VoteCount = 3 },
                                new APIBeatmapTag { TagId = 8, VoteCount = 3 },
                                new APIBeatmapTag { TagId = 23, VoteCount = 3 },
                            ];
                            Scheduler.AddDelayed(() => getBeatmapSetRequest.TriggerSuccess(beatmapSet), 100);
                            return true;
                        }

                        case AddBeatmapTagRequest:
                        case RemoveBeatmapTagRequest:
                        {
                            Scheduler.AddDelayed(request.TriggerSuccess, 100);
                            return true;
                        }
                    }

                    return false;
                });
            });

            loadResultsScreen(() =>
            {
                score = TestResources.CreateTestScoreInfo();

                score.OnlineID = onlineScoreID++;
                score.HitEvents = TestSceneStatisticsPanel.CreatePositionDistributedHitEvents();
                score.Accuracy = 0.99;
                score.Rank = ScoreRank.D;

                score.Statistics[HitResult.Miss] = 2;

                beatmap = score.BeatmapInfo = Beatmap.Value.BeatmapInfo;

                return screen = createResultsScreen(score);
            });

            AddStep("click panel", () => screen.ChildrenOfType<ScorePanel>().Single(p => p.State == PanelState.Expanded).TriggerClick());

            AddStep("display overall stats update",
                () => ((Bindable<ScoreBasedUserStatisticsUpdate>)resultsContainer.UserStatisticsWatcher.LatestUpdate).Value = new ScoreBasedUserStatisticsUpdate(score,
                    new UserStatistics
                    {
                        GlobalRank = 12_345,
                        Accuracy = 98.99,
                        MaxCombo = 500,
                        RankedScore = 23_123_543_456,
                        TotalScore = 123_123_543_456,
                        PP = 5_072
                    },
                    new UserStatistics
                    {
                        GlobalRank = 12_301,
                        Accuracy = 99.07,
                        MaxCombo = 999,
                        RankedScore = 23_126_543_456,
                        TotalScore = 123_128_543_456,
                        PP = 5_072
                    }
                ));
        }

        [Test]
        public void TestV2Layout()
        {
            TestResultsScreen screen = null;
            ScoreInfo score = null;

            AddStep("use argon skin", () => skins.CurrentSkinInfo.Value = ArgonSkin.CreateInfo().ToLiveUnmanaged());
            AddStep("load results", () =>
            {
                score = TestResources.CreateTestScoreInfo();
                Child = resultsContainer = new TestResultsContainer(screen = createResultsScreen(score));
            });
            AddUntilStep("v2 panel loaded", () => screen.ChildrenOfType<V2ResultsPanel>().Any(p => p.IsLoaded));
            AddStep("finish entrance", () => view(screen).FinishAnimating());
            AddAssert("v2 presentation", () => screen.Presentation.Value, () => Is.EqualTo(ResultsPresentation.V2));
            AddAssert("v2 panel present", () => screen.ChildrenOfType<V2ResultsPanel>().Single().IsPresent);
            AddAssert("no default layout", () => !screen.ChildrenOfType<ScorePanelList>().Any());

            AddStep("show leaderboard", () => screen.ChildrenOfType<V2ResultsFooter>().Single().RankingButton.TriggerClick());
            AddUntilStep("leaderboard popover visible", () => screen.ChildrenOfType<V2ResultsScoreButton.ScoresPopover>().Any(p => p.IsPresent));
            AddAssert("v2 panel still visible", () => screen.ChildrenOfType<V2ResultsPanel>().Single().IsPresent);
            AddAssert("v2 footer still visible", () => screen.ChildrenOfType<V2ResultsFooter>().Single().IsPresent);
            AddAssert("back closes leaderboard", () => screen.OnBackButton());
            AddUntilStep("leaderboard popover hidden", () => !screen.ChildrenOfType<V2ResultsScoreButton.ScoresPopover>().Any(p => p.IsPresent));
            AddAssert("v2 panel visible", () => screen.ChildrenOfType<V2ResultsPanel>().Single().IsPresent);
            AddAssert("overview score selected", () => ReferenceEquals(screen.SelectedScore.Value, score));

            AddStep("show statistics from circle", () => screen.ChildrenOfType<V2ResultsPanel>().Single().ChildrenOfType<V2ResultsButton>().Single(b => b.Name == "Show score details").TriggerClick());
            AddUntilStep("statistics visible", () => screen.ChildrenOfType<StatisticsPanel>().Any(p => p.IsPresent && p.State.Value == Visibility.Visible));
            AddAssert("back closes statistics", () => screen.OnBackButton());
            AddAssert("footer still shown", () => screen.ChildrenOfType<V2ResultsFooter>().Single().IsPresent);
            AddAssert("retry enabled for local play", () => screen.ChildrenOfType<V2ResultsFooter>().Single().RetryButton.Enabled.Value);

            AddStep("show statistics from footer", () => screen.ChildrenOfType<V2ResultsFooter>().Single().DetailsButton.TriggerClick());
            AddUntilStep("footer opens statistics", () => screen.ChildrenOfType<StatisticsPanel>().Any(p => p.IsPresent && p.State.Value == Visibility.Visible));
            AddStep("select closes statistics", () => view(screen).Select());
            AddAssert("statistics hidden", () => !screen.ChildrenOfType<V2ResultsPanel>().Single().DetailsVisible.Value);

            AddUntilStep("scores fetched", () => ((IResultsScreenV2)screen).Scores.Count > 1);
            AddStep("select another score", () => ((IResultsScreenV2)screen).SelectScore(((IResultsScreenV2)screen).Scores.Last()));
            AddUntilStep("panel follows the selection", () => screen.ChildrenOfType<V2ResultsPanel>().SingleOrDefault()?.IsLoaded == true
                                                              && !ReferenceEquals(screen.SelectedScore.Value, score));
            AddAssert("back exits", () => !screen.OnBackButton());
        }

        private int onlineScoreID = 1;

        [TestCase(1, ScoreRank.X, 0)]
        [TestCase(0.9999, ScoreRank.S, 0)]
        [TestCase(0.975, ScoreRank.S, 0)]
        [TestCase(0.975, ScoreRank.A, 1)]
        [TestCase(0.925, ScoreRank.A, 5)]
        [TestCase(0.85, ScoreRank.B, 9)]
        [TestCase(0.75, ScoreRank.C, 11)]
        [TestCase(0.5, ScoreRank.D, 21)]
        [TestCase(0.2, ScoreRank.D, 51)]
        public void TestResultsWithPlayer(double accuracy, ScoreRank rank, int missCount)
        {
            TestResultsScreen screen = null;

            loadResultsScreen(() =>
            {
                var score = TestResources.CreateTestScoreInfo();

                score.OnlineID = onlineScoreID++;
                score.HitEvents = TestSceneStatisticsPanel.CreatePositionDistributedHitEvents();
                score.Accuracy = accuracy;
                score.Rank = rank;
                score.Statistics[HitResult.Miss] = missCount;

                return screen = createResultsScreen(score);
            });
            AddUntilStep("wait for loaded", () => screen.IsLoaded);
            AddAssert("retry overlay present", () => screen.RetryOverlay != null);
        }

        [Test]
        public void TestResultsWithoutPlayer()
        {
            TestResultsScreen screen = null;
            OsuScreenStack stack;

            AddStep("load results", () =>
            {
                Child = stack = new OsuScreenStack
                {
                    RelativeSizeAxes = Axes.Both
                };

                var score = TestResources.CreateTestScoreInfo();

                stack.Push(screen = createResultsScreen(score));
            });
            AddUntilStep("wait for loaded", () => screen.IsLoaded);
            AddAssert("retry overlay not present", () => screen.RetryOverlay == null);
        }

        [Test]
        public void TestResultsForUnranked()
        {
            UnrankedSoloResultsScreen screen = null;

            loadResultsScreen(() => screen = createUnrankedSoloResultsScreen());
            AddUntilStep("wait for loaded", () => screen.IsLoaded);
            AddAssert("retry overlay present", () => screen.RetryOverlay != null);
        }

        [Test]
        public void TestResultsWithFailingRank()
        {
            TestResultsScreen screen = null;

            loadResultsScreen(() =>
            {
                var score = TestResources.CreateTestScoreInfo();

                score.OnlineID = onlineScoreID++;
                score.HitEvents = TestSceneStatisticsPanel.CreatePositionDistributedHitEvents();
                score.Rank = ScoreRank.F;
                return screen = createResultsScreen(score);
            });
            AddUntilStep("wait for loaded", () => screen.IsLoaded);
            AddAssert("retry overlay present", () => screen.RetryOverlay != null);
            AddAssert("no badges displayed", () => this.ChildrenOfType<RankBadge>().All(b => !b.IsPresent));
        }

        [Test]
        public void TestResultsWithFailingRankOnLegacySkin()
        {
            TestResultsScreen screen = null;

            AddStep("set legacy skin", () => skins.CurrentSkinInfo.Value = skins.DefaultClassicSkin.SkinInfo);

            AddStep("load results", () =>
            {
                var score = TestResources.CreateTestScoreInfo();

                score.OnlineID = onlineScoreID++;
                score.HitEvents = TestSceneStatisticsPanel.CreatePositionDistributedHitEvents();
                score.Rank = ScoreRank.F;
                Child = resultsContainer = new TestResultsContainer(screen = createResultsScreen(score));
            });
            AddUntilStep("wait for loaded", () => screen.IsLoaded);
            AddUntilStep("legacy grade shown", () => screen.ChildrenOfType<LegacyRankingGrade>().Any(g => g.IsLoaded));
            AddAssert("retry overlay present", () => screen.RetryOverlay != null);
            AddAssert("no badges displayed", () => this.ChildrenOfType<RankBadge>().All(b => !b.IsPresent));
        }

        [Test]
        public void TestShowHideStatisticsViaOutsideClick()
        {
            TestResultsScreen screen = null;

            loadResultsScreen(() => screen = createResultsScreen());
            AddUntilStep("wait for load", () => this.ChildrenOfType<ScorePanelList>().Single().AllPanelsVisible);

            AddStep("click expanded panel", () =>
            {
                var expandedPanel = this.ChildrenOfType<ScorePanel>().Single(p => p.State == PanelState.Expanded);
                InputManager.MoveMouseTo(expandedPanel);
                InputManager.Click(MouseButton.Left);
            });

            AddAssert("statistics shown", () => this.ChildrenOfType<StatisticsPanel>().Single().State.Value == Visibility.Visible);

            AddUntilStep("expanded panel at the left of the screen", () =>
            {
                var expandedPanel = this.ChildrenOfType<ScorePanel>().Single(p => p.State == PanelState.Expanded);
                return expandedPanel.ScreenSpaceDrawQuad.TopLeft.X - screen.ScreenSpaceDrawQuad.TopLeft.X < 150;
            });

            AddStep("click to right of panel", () =>
            {
                var expandedPanel = this.ChildrenOfType<ScorePanel>().Single(p => p.State == PanelState.Expanded);
                InputManager.MoveMouseTo(expandedPanel.ScreenSpaceDrawQuad.TopRight + new Vector2(50, 0));
                InputManager.Click(MouseButton.Left);
            });

            AddAssert("statistics hidden", () => this.ChildrenOfType<StatisticsPanel>().Single().State.Value == Visibility.Hidden);

            AddUntilStep("expanded panel in centre of screen", () =>
            {
                // the default layout is a skin component, so its panels may not have loaded yet.
                var expandedPanel = this.ChildrenOfType<ScorePanel>().SingleOrDefault(p => p.State == PanelState.Expanded);
                return expandedPanel != null && Precision.AlmostEquals(expandedPanel.ScreenSpaceDrawQuad.Centre.X, screen.ScreenSpaceDrawQuad.Centre.X, 1);
            });
        }

        [Test]
        public void TestShowHideStatistics()
        {
            TestResultsScreen screen = null;

            loadResultsScreen(() => screen = createResultsScreen());
            AddUntilStep("wait for load", () => this.ChildrenOfType<ScorePanelList>().Single().AllPanelsVisible);

            AddStep("click expanded panel", () =>
            {
                var expandedPanel = this.ChildrenOfType<ScorePanel>().Single(p => p.State == PanelState.Expanded);
                InputManager.MoveMouseTo(expandedPanel);
                InputManager.Click(MouseButton.Left);
            });

            AddAssert("statistics shown", () => this.ChildrenOfType<StatisticsPanel>().Single().State.Value == Visibility.Visible);

            AddUntilStep("expanded panel at the left of the screen", () =>
            {
                var expandedPanel = this.ChildrenOfType<ScorePanel>().Single(p => p.State == PanelState.Expanded);
                return expandedPanel.ScreenSpaceDrawQuad.TopLeft.X - screen.ScreenSpaceDrawQuad.TopLeft.X < 150;
            });

            AddStep("click expanded panel", () =>
            {
                var expandedPanel = this.ChildrenOfType<ScorePanel>().Single(p => p.State == PanelState.Expanded);
                InputManager.MoveMouseTo(expandedPanel);
                InputManager.Click(MouseButton.Left);
            });

            AddAssert("statistics hidden", () => this.ChildrenOfType<StatisticsPanel>().Single().State.Value == Visibility.Hidden);

            AddUntilStep("expanded panel in centre of screen", () =>
            {
                // the default layout is a skin component, so its panels may not have loaded yet.
                var expandedPanel = this.ChildrenOfType<ScorePanel>().SingleOrDefault(p => p.State == PanelState.Expanded);
                return expandedPanel != null && Precision.AlmostEquals(expandedPanel.ScreenSpaceDrawQuad.Centre.X, screen.ScreenSpaceDrawQuad.Centre.X, 1);
            });
        }

        [Test]
        public void TestShowStatisticsAndClickOtherPanel()
        {
            TestResultsScreen screen = null;

            loadResultsScreen(() => screen = createResultsScreen());
            AddUntilStep("wait for load", () => this.ChildrenOfType<ScorePanelList>().Single().AllPanelsVisible);

            ScorePanel expandedPanel = null;
            ScorePanel contractedPanel = null;

            AddUntilStep("retrieve expanded panel",
                () => expandedPanel = this.ChildrenOfType<ScorePanel>().Single(p => p.State == PanelState.Expanded),
                () => Is.Not.Null);
            AddUntilStep("retrieve contracted panel",
                () => contractedPanel = this.ChildrenOfType<ScorePanel>().First(p => p.State == PanelState.Contracted && p.ScreenSpaceDrawQuad.TopLeft.X > screen.ScreenSpaceDrawQuad.TopLeft.X),
                () => Is.Not.Null);

            AddStep("click expanded panel then contracted panel", () =>
            {
                InputManager.MoveMouseTo(expandedPanel);
                InputManager.Click(MouseButton.Left);

                InputManager.MoveMouseTo(contractedPanel);
                InputManager.Click(MouseButton.Left);
            });

            AddAssert("statistics shown", () => this.ChildrenOfType<StatisticsPanel>().Single().State.Value == Visibility.Visible);

            AddAssert("contracted panel still contracted", () => contractedPanel.State == PanelState.Contracted);
            AddAssert("expanded panel still expanded", () => expandedPanel.State == PanelState.Expanded);
        }

        [Test]
        public void TestFetchScoresAfterShowingStatistics()
        {
            DelayedFetchResultsScreen screen = null;

            var tcs = new TaskCompletionSource<bool>();

            loadResultsScreen(() => screen = new DelayedFetchResultsScreen(TestResources.CreateTestScoreInfo(), tcs.Task));

            AddUntilStep("wait for loaded", () => screen.IsLoaded);

            AddStep("click expanded panel", () =>
            {
                var expandedPanel = this.ChildrenOfType<ScorePanel>().Single(p => p.State == PanelState.Expanded);
                InputManager.MoveMouseTo(expandedPanel);
                InputManager.Click(MouseButton.Left);
            });

            AddAssert("no fetch yet", () => !screen.FetchCompleted);

            AddStep("allow fetch", () => tcs.SetResult(true));

            AddUntilStep("wait for fetch", () => screen.FetchCompleted);
            AddAssert("expanded panel still on screen", () => this.ChildrenOfType<ScorePanel>().Single(p => p.State == PanelState.Expanded).ScreenSpaceDrawQuad.TopLeft.X > 0);
        }

        [Test]
        public void TestDownloadButtonInitiallyDisabled()
        {
            TestResultsScreen screen = null;

            loadResultsScreen(() => screen = createResultsScreen());
            // the default layout is a skin component, which may load after the scores have arrived.
            AddUntilStep("wait for load", () => this.ChildrenOfType<ScorePanelList>().Single() is var list && list.GetScorePanels().Count() > 1 && list.AllPanelsVisible);

            AddAssert("download button is disabled", () => !screen.ChildrenOfType<DownloadButton>().Last().Enabled.Value);

            AddStep("click contracted panel", () =>
            {
                var contractedPanel = this.ChildrenOfType<ScorePanel>().First(p => p.State == PanelState.Contracted && p.ScreenSpaceDrawQuad.TopLeft.X > screen.ScreenSpaceDrawQuad.TopLeft.X);
                InputManager.MoveMouseTo(contractedPanel);
                InputManager.Click(MouseButton.Left);
            });

            AddAssert("download button is enabled", () => screen.ChildrenOfType<DownloadButton>().Last().Enabled.Value);
        }

        [Test]
        public void TestRulesetWithNoPerformanceCalculator()
        {
            var ruleset = new RulesetWithNoPerformanceCalculator();
            var score = TestResources.CreateTestScoreInfo(ruleset.RulesetInfo);

            loadResultsScreen(() => createResultsScreen(score));
            AddUntilStep("wait for load", () => this.ChildrenOfType<ScorePanelList>().Single().AllPanelsVisible);

            AddAssert("PP displayed as 0", () =>
            {
                var performance = this.ChildrenOfType<PerformanceStatistic>().Single();
                var counter = performance.ChildrenOfType<StatisticCounter>().Single();
                return counter.Current.Value == 0;
            });
        }

        [Test]
        public void TestSkinnableResultsOverlays()
        {
            TestResultsScreen screen = null;
            Mod[] initialGlobalMods = null;

            // The previous test's results screen still holds the mods lease until it is disposed.
            AddStep("clear previous results", Clear);
            AddUntilStep("mods lease returned", () => !SelectedMods.Disabled);
            AddStep("set global mods", () =>
            {
                SelectedMods.Value = [new OsuModEasy()];
                initialGlobalMods = SelectedMods.Value.ToArray();
            });
            AddStep("load results", () => Child = resultsContainer = new TestResultsContainer(screen = createResultsScreen()));
            AddUntilStep("default layout loaded", () => screen.ChildrenOfType<ScorePanelList>().Any(p => p.IsLoaded && p.IsPresent));
            AddAssert("global mods preserved", () => SelectedMods.Value.SequenceEqual(initialGlobalMods!));

            AddStep("toggle ranking overlay", () => ((IResultsScreenV2)screen).ToggleOverlay(ResultsV2OverlayMode.Ranking));
            AddUntilStep("ranking overlay shown", () => ((IResultsScreenV2)screen).ActiveOverlay.Value == ResultsV2OverlayMode.Ranking);
            AddAssert("back closes overlay", () => screen.OnBackButton() && ((IResultsScreenV2)screen).ActiveOverlay.Value == ResultsV2OverlayMode.None);

            AddStep("toggle more statistics overlay", () => ((IResultsScreenV2)screen).ToggleOverlay(ResultsV2OverlayMode.MoreStatistics));
            AddUntilStep("more statistics shown", () => screen.ChildrenOfType<StatisticsPanel>().Any(p => p.IsPresent));
            AddStep("close overlay", () => screen.OnBackButton());

            AddStep("toggle catalogue overlay", () => ((IResultsScreenV2)screen).ToggleOverlay(ResultsV2OverlayMode.Catalogue));
            AddUntilStep("catalogue controls shown", () => screen.ChildrenOfType<UserTagControl>().Any(t => t.IsPresent));
            AddStep("close catalogue", () => screen.OnBackButton());

            // a layout without an online ranking of its own opens as an overlay.
            AddStep("open online ranking overlay", () => ((IResultsScreenV2)screen).ToggleOverlay(ResultsV2OverlayMode.OnlineRanking));
            AddAssert("online ranking overlay active", () => ((IResultsScreenV2)screen).ActiveOverlay.Value == ResultsV2OverlayMode.OnlineRanking);
            AddStep("close online ranking", () => screen.OnBackButton());

            AddStep("clear results", Clear);
            AddUntilStep("mods lease returned", () => !SelectedMods.Disabled);
            AddStep("reset mods", () => SelectedMods.SetDefault());
        }

        private void loadResultsScreen(Func<ResultsScreen> createResults)
        {
            ResultsScreen results = null;

            AddStep("load results", () => Child = resultsContainer = new TestResultsContainer(results = createResults()));

            // expanded panel should be centered the moment results screen is loaded
            // but can potentially be scrolled away on certain specific load scenarios.
            // see: https://github.com/ppy/osu/issues/18226
            AddUntilStep("expanded panel in centre of screen", () =>
            {
                // the default layout is a skin component, so its panels may not have loaded yet.
                var expandedPanel = this.ChildrenOfType<ScorePanel>().SingleOrDefault(p => p.State == PanelState.Expanded);
                return expandedPanel != null && Precision.AlmostEquals(expandedPanel.ScreenSpaceDrawQuad.Centre.X, results.ScreenSpaceDrawQuad.Centre.X, 1);
            });
        }

        private static readonly UserStatistics statistics_before = new UserStatistics
        {
            GlobalRank = 12345,
            Accuracy = 97.12,
            MaxCombo = 1500,
            RankedScore = 1_234_567_890,
            TotalScore = 4_567_890_123,
            PP = 4321,
            Level = new UserStatistics.LevelInfo { Current = 100, Progress = 40 },
        };

        private static readonly UserStatistics statistics_after = new UserStatistics
        {
            GlobalRank = 12301,
            Accuracy = 97.15,
            MaxCombo = 1500,
            RankedScore = 1_235_001_234,
            TotalScore = 4_568_174_660,
            PP = 4330,
            Level = new UserStatistics.LevelInfo { Current = 100, Progress = 42 },
        };

        private Drawable backgroundRays() => this.ChildrenOfType<LegacyRankingBackgroundOverlay>().Single().ChildrenOfType<Sprite>().Single();

        private static SkinnableResultsView view(ResultsScreen screen) => screen.ChildrenOfType<SkinnableResultsView>().Single();

        private TestResultsScreen createResultsScreen(ScoreInfo score = null) => new TestResultsScreen(score ?? TestResources.CreateTestScoreInfo());

        private UnrankedSoloResultsScreen createUnrankedSoloResultsScreen() => new UnrankedSoloResultsScreen(TestResources.CreateTestScoreInfo());

        public partial class TestLocalUserStatisticsProvider : LocalUserStatisticsProvider
        {
            public void Set(UserStatistics statistics, RulesetInfo ruleset) => UpdateStatistics(statistics, ruleset);
        }

        private partial class TestResultsContainer : Container
        {
            [Cached(typeof(Player))]
            public readonly Player Player = new TestPlayer();

            [Cached(typeof(UserStatisticsWatcher))]
            public readonly UserStatisticsWatcher UserStatisticsWatcher;

            [Cached(typeof(LocalUserStatisticsProvider))]
            public readonly TestLocalUserStatisticsProvider StatisticsProvider = new TestLocalUserStatisticsProvider();

            public TestResultsContainer(IScreen screen)
            {
                RelativeSizeAxes = Axes.Both;
                OsuScreenStack stack;

                InternalChildren = new Drawable[]
                {
                    StatisticsProvider,
                    UserStatisticsWatcher = new UserStatisticsWatcher(StatisticsProvider),
                    stack = new OsuScreenStack
                    {
                        RelativeSizeAxes = Axes.Both,
                    }
                };

                stack.Push(screen);
            }
        }

        private partial class TestResultsScreen : SoloResultsScreen
        {
            public HotkeyRetryOverlay RetryOverlay;

            public TestResultsScreen(ScoreInfo score)
                : base(score)
            {
                AllowRetry = true;
                IsLocalPlay = true;
            }

            protected override void LoadComplete()
            {
                base.LoadComplete();

                RetryOverlay = InternalChildren.OfType<HotkeyRetryOverlay>().SingleOrDefault();
            }

            protected override Task<ScoreInfo[]> FetchScores()
            {
                var scores = new ScoreInfo[20];

                for (int i = 0; i < scores.Length; i++)
                {
                    var score = TestResources.CreateTestScoreInfo();
                    score.TotalScore += 10 - i;
                    score.HasOnlineReplay = true;
                    scores[i] = score;
                }

                return Task.FromResult(scores);
            }
        }

        private partial class DelayedFetchResultsScreen : TestResultsScreen
        {
            private readonly Task fetchWaitTask;

            public bool FetchCompleted { get; private set; }

            public DelayedFetchResultsScreen(ScoreInfo score, Task fetchWaitTask = null)
                : base(score)
            {
                this.fetchWaitTask = fetchWaitTask ?? Task.CompletedTask;
            }

            protected override Task<ScoreInfo[]> FetchScores()
            {
                return Task.Run(async () =>
                {
                    await fetchWaitTask;

                    var scores = new ScoreInfo[20];

                    for (int i = 0; i < scores.Length; i++)
                    {
                        var score = TestResources.CreateTestScoreInfo();
                        score.TotalScore += 10 - i;
                        scores[i] = score;
                    }

                    Schedule(() => FetchCompleted = true);

                    return scores;
                });
            }
        }

        private partial class UnrankedSoloResultsScreen : SoloResultsScreen
        {
            public HotkeyRetryOverlay RetryOverlay;

            public UnrankedSoloResultsScreen(ScoreInfo score)
                : base(score)
            {
                AllowRetry = true;
                Score!.BeatmapInfo!.OnlineID = 0;
                Score.BeatmapInfo.Status = BeatmapOnlineStatus.Pending;
            }

            protected override void LoadComplete()
            {
                base.LoadComplete();

                RetryOverlay = InternalChildren.OfType<HotkeyRetryOverlay>().SingleOrDefault();
            }
        }

        private class RulesetWithNoPerformanceCalculator : OsuRuleset
        {
            public override PerformanceCalculator CreatePerformanceCalculator() => null!;
        }
    }
}
