// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE-OSU file in the repository root for full licence text.

using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics.Lines;
using osu.Framework.Testing;
using osu.Framework.Utils;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Osu;
using osu.Game.Rulesets.Osu.Objects;
using osu.Game.Rulesets.Scoring;
using osu.Game.Scoring;
using osu.Game.Screens.RankingV2.Legacy;
using osu.Game.Tests.Visual.Ranking;

namespace osu.Game.Tests.Visual.RankingV2
{
    public partial class TestSceneLegacyRankingHealthGraph : SkinnableTestScene
    {
        protected override Ruleset CreateRulesetForSkinProvider() => new OsuRuleset();

        [Cached(typeof(IBindable<IScoreInfo>))]
        private readonly Bindable<IScoreInfo> score = new Bindable<IScoreInfo>();

        [SetUpSteps]
        public void SetUpSteps()
        {
            AddStep("set score", () => score.Value = createScore());
            AddStep("create content", () => SetContents(_ => new LegacyRankingHealthGraph()));
        }

        [Test]
        public void TestHealthGraph()
        {
            AddToggleStep("toggle outline", t =>
            {
                foreach (var outline in this.ChildrenOfType<OutlineBox>())
                    outline.Alpha = t ? 1 : 0;
            });
            AddStep("begin animation", () =>
            {
                foreach (var graph in this.ChildrenOfType<LegacyRankingHealthGraph>())
                    graph.StartAnimating(Time.Current);
            });
            AddStep("cancel animation", () =>
            {
                foreach (var graph in this.ChildrenOfType<LegacyRankingHealthGraph>())
                    graph.FinishAnimating();
            });

            AddStep("score with 1 point on health graph", () => score.Value = createScore(1));
            AddStep("score with 2 points on health graph", () => score.Value = createScore(2));
            AddStep("score with very many points on health graph", () => score.Value = createScore(10000));
            AddStep("score with zero time span on health graph", () =>
            {
                var zeroSpan = createScore(2);
                zeroSpan.HealthGraph =
                [
                    new HealthValue(1000, 1.0),
                    new HealthValue(1000, 0.5),
                ];
                score.Value = zeroSpan;
            });
            AddAssert("no NaN vertices on zero span", () => this.ChildrenOfType<SmoothPath>().All(p => p.Vertices.All(v => float.IsFinite(v.X) && float.IsFinite(v.Y))));
            AddStep("score with empty health graph falls back to hit events", () =>
            {
                var fallbackScore = createScore(0);
                fallbackScore.HitEvents =
                [
                    new HitEvent(0, 1000, HitResult.Great, new HitCircle { StartTime = 1000 }, null, null),
                    new HitEvent(-10, 2000, HitResult.Ok, new HitCircle { StartTime = 2000 }, null, null),
                    new HitEvent(5, 3000, HitResult.Miss, new HitCircle { StartTime = 3000 }, null, null),
                    new HitEvent(0, 4000, HitResult.Great, new HitCircle { StartTime = 4000 }, null, null),
                ];
                score.Value = fallbackScore;
            });
            AddAssert("fallback path has vertices", () => this.ChildrenOfType<SmoothPath>().First().Vertices.Count > 2);
            AddAssert("no NaN vertices", () => this.ChildrenOfType<SmoothPath>().All(p => p.Vertices.All(v => float.IsFinite(v.X) && float.IsFinite(v.Y))));
        }

        private static ScoreInfo createScore(int healthPoints = 30)
        {
            var graph = new List<HealthValue>();

            for (int i = 0; i < healthPoints; ++i)
                graph.Add(new HealthValue(1500 * i, RNG.NextDouble()));

            var score = new ScoreInfo
            {
                HealthGraph = graph,
                HitEvents = TestSceneStatisticsPanel.CreatePositionDistributedHitEvents(),
            };
            return score;
        }
    }
}
