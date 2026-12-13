// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Threading;
using NUnit.Framework;
using osu.Game.Beatmaps;
using osu.Game.Models;
using osu.Game.Rulesets;
using osu.Game.Scoring;
using osu.Game.Screens.Manage;
using osu.Game.Skinning;
using osu.Game.Tests.Database;

namespace osu.Game.Tests.NonVisual.Manage
{
    public class ManageLazerStatisticsTest : RealmTest
    {
        [Test]
        public void TestCountsActiveContent() => RunTestWithRealmAsync(async (realm, storage) =>
        {
            realm.Write(r =>
            {
                var active = r.Add(new BeatmapSetInfo());
                var deleted = r.Add(new BeatmapSetInfo { DeletePending = true });
                var ruleset = r.Find<RulesetInfo>(@"osu") ?? r.Add(new RulesetInfo { ShortName = @"osu" });
                var beatmap = r.Add(new BeatmapInfo { BeatmapSet = active, Ruleset = ruleset });
                r.Add(new BeatmapInfo { BeatmapSet = deleted, Ruleset = ruleset });
                r.Add(new BeatmapInfo { Ruleset = ruleset });

                r.Add(new SkinInfo());
                r.Add(new SkinInfo { DeletePending = true });
                r.Add(new ScoreInfo(beatmap, ruleset));
                r.Add(new ScoreInfo(beatmap, ruleset)).Files.Add(new RealmNamedFileUsage(new RealmFile { Hash = @"test" }, @"replay.osr"));
            });

            using var instance = new LazerManageInstance(storage.GetFullPath(string.Empty), realm);
            ManageStatistics statistics = await instance.LoadStatisticsAsync(null, CancellationToken.None);

            Assert.That(statistics.IsComplete, Is.True);
            Assert.That(statistics.BeatmapSets, Is.EqualTo(1));
            Assert.That(statistics.Difficulties, Is.EqualTo(1));
            Assert.That(statistics.Skins, Is.EqualTo(1));
            Assert.That(statistics.Replays, Is.EqualTo(1));
            Assert.That(statistics.StorageBytes, Is.Positive);
        });
    }
}
