// Copyright (c) ppy Pty Ltd <contact@ppy.sh> & GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE & LICENCE-OSU file in the repository root for full licence text.

using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Graphics.Containers;
using osu.Framework.Testing;
using osu.Framework.Utils;
using osu.Game.Beatmaps;
using osu.Game.Database;
using osu.Game.Graphics.UserInterface;
using osu.Game.Localisation;
using osu.Game.Overlays.SkinEditor;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Scoring;
using osu.Game.Scoring;
using osu.Game.Screens.Ranking;
using osu.Game.Screens.RankingV2;
using osu.Game.Screens.RankingV2.Legacy;
using osu.Game.Skinning;
using osu.Game.Tests.Resources;
using osu.Game.Tests.Visual.Ranking;
using Realms;

namespace osu.Game.Tests.Visual.RankingV2
{
    public partial class TestSceneSkinnableResults : ScreenTestScene
    {
        [Resolved]
        private RealmAccess realm { get; set; } = null!;

        [Resolved]
        private BeatmapManager beatmaps { get; set; } = null!;

        [Resolved]
        private SkinManager skins { get; set; } = null!;

        [Resolved]
        private RulesetStore rulesets { get; set; } = null!;

        private int onlineScoreID = 1;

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
        }

        [TestCase(@"argon")]
        [TestCase(@"triangles")]
        [TestCase(@"classic")]
        public void TestDisplay(string skin)
        {
            TestResultsScreen results = null!;
            SkinEditorOverlay skinEditor = null!;

            AddStep($"set {skin} skin", () => skins.CurrentSkinInfo.Value = skin switch
            {
                @"triangles" => TrianglesSkin.CreateInfo().ToLiveUnmanaged(),
                @"classic" => skins.DefaultClassicSkin.SkinInfo,
                _ => ArgonSkin.CreateInfo().ToLiveUnmanaged(),
            });
            AddStep("create screen", () =>
            {
                LoadScreen(results = new TestResultsScreen(createTestScore()));
                // dodgy as hell but it's annoying to set this up otherwise.
                // TL;DR: the intention is to add the skin editor *outside* of the scaling container
                // but tricks like `base.Content.Add()` don't work here because that is *inside* the scaling container already
                // which makes the skin editor look broken
                ((Container)ScalingContainer.Parent!).Add(skinEditor = new SkinEditorOverlay(ScalingContainer));
                skinEditor.SetTarget(results);
            });
            AddUntilStep("layers loaded", () => results.ChildrenOfType<SkinnableResultsView>().SingleOrDefault()?.Layers.All(l => l.ComponentsLoaded) == true);
            AddStep("start animating", () => results.ChildrenOfType<SkinnableResultsView>().Single().StartAnimating());
            AddStep("finish animating", () => results.ChildrenOfType<SkinnableResultsView>().Single().FinishAnimating());
            AddToggleStep("toggle skin editor", b => skinEditor.State.Value = b ? Visibility.Visible : Visibility.Hidden);
        }

        private partial class TestResultsScreen : SoloResultsScreen
        {
            public TestResultsScreen(ScoreInfo score)
                : base(score)
            {
            }

            protected override Task<ScoreInfo[]> FetchScores() => Task.FromResult<ScoreInfo[]>([]);
        }

        private ScoreInfo createTestScore()
        {
            var rulesetInfo = rulesets.GetRuleset(RNG.Next(0, 4));
            var rulesetInstance = rulesetInfo!.CreateInstance();
            var score = TestResources.CreateTestScoreInfo(rulesetInfo);

            score.OnlineID = onlineScoreID++;
            score.HitEvents = TestSceneStatisticsPanel.CreatePositionDistributedHitEvents();
            score.Accuracy = RNG.NextDouble(0.7, 1);
            score.Rank = rulesetInstance.CreateScoreProcessor().RankFromScore(score.Accuracy, score.Statistics);
            score.PP = 138.4234;

            score.Statistics[HitResult.Miss] = RNG.NextBool() ? 2 : 0;
            score.TotalScore = RNG.Next(0, 1_200_001);

            score.BeatmapInfo = Beatmap.Value.BeatmapInfo;
            score.MaxCombo = RNG.NextBool() ? score.GetMaximumAchievableCombo() : 999;

            score.HasOnlineReplay = true;

            for (int i = 0; i < 500; ++i)
                score.HealthGraph.Add(new HealthValue(1500 * i, RNG.NextDouble()));

            return score;
        }
    }
}
