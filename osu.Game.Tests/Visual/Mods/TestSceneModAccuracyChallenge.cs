// Copyright (c) ppy Pty Ltd <contact@ppy.sh> & GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE & LICENCE-OSU file in the repository root for full licence text.

using System.Linq;
using NUnit.Framework;
using osu.Game.Beatmaps;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Objects;
using osu.Game.Rulesets.Osu;
using osu.Game.Rulesets.Osu.Mods;
using osu.Game.Rulesets.Osu.Objects;
using osuTK;

namespace osu.Game.Tests.Visual.Mods
{
    public partial class TestSceneModAccuracyChallenge : ModTestScene
    {
        protected override Ruleset CreatePlayerRuleset() => new OsuRuleset();

        protected override TestPlayer CreateModPlayer(Ruleset ruleset)
        {
            var player = base.CreateModPlayer(ruleset);
            return player;
        }

        protected override bool AllowFail => true;

        [Test]
        public void TestMaximumAchievableAccuracy() =>
            CreateModTest(new ModTestData
            {
                Mod = new OsuModAccuracyChallenge
                {
                    MinimumAccuracy = { Value = 0.6 }
                },
                Autoplay = false,
                CreateBeatmap = () => new Beatmap
                {
                    HitObjects = Enumerable.Range(0, 5).Select(i => new HitCircle
                    {
                        StartTime = i * 250,
                        Position = new Vector2(i * 50)
                    }).Cast<HitObject>().ToList()
                },
                PassCondition = () => Player.GameplayState.HasFailed && Player.ScoreProcessor.JudgedHits >= 3
            });

        [Test]
        public void TestStandardAccuracy() =>
            CreateModTest(new ModTestData
            {
                Mod = new OsuModAccuracyChallenge
                {
                    MinimumAccuracy = { Value = 0.6 },
                    AccuracyJudgeMode = { Value = ModAccuracyChallenge.AccuracyMode.Standard }
                },
                Autoplay = false,
                CreateBeatmap = () => new Beatmap
                {
                    HitObjects = Enumerable.Range(0, 5).Select(i => new HitCircle
                    {
                        StartTime = i * 250,
                        Position = new Vector2(i * 50)
                    }).Cast<HitObject>().ToList()
                },
                PassCondition = () => Player.GameplayState.HasFailed && Player.ScoreProcessor.JudgedHits >= 1
            });

        [Test]
        public void TestRewindingPastFailureAndReplaying()
        {
            TestStandardAccuracy();

            AddUntilStep("wait for failure", () => Player.GameplayState.HasFailed);

            AddStep("rewind and replay all judgements", () =>
            {
                // mirrors the order the player applies and reverts results in.
                var results = Player.Results.ToList();

                foreach (var result in Enumerable.Reverse(results))
                {
                    Player.HealthProcessor.RevertResult(result);
                    Player.ScoreProcessor.RevertResult(result);
                }

                foreach (var result in results)
                {
                    Player.HealthProcessor.ApplyResult(result);
                    Player.ScoreProcessor.ApplyResult(result);
                }
            });

            AddAssert("health processor failed again", () => Player.HealthProcessor.HasFailed);
            AddAssert("player still failed", () => Player.GameplayState.HasFailed);
        }
    }
}
