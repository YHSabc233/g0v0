// Copyright (c) ppy Pty Ltd <contact@ppy.sh> & GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE & LICENCE-OSU file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Moq;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Extensions;
using osu.Framework.Platform;
using osu.Framework.Testing;
using osu.Game.Beatmaps;
using osu.Game.Configuration;
using osu.Game.Database;
using osu.Game.Localisation;
using osu.Game.Overlays;
using osu.Game.Overlays.Notifications;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Osu.Mods;
using osu.Game.Scoring;
using osu.Game.Scoring.Legacy;
using osu.Game.Screens.Play;
using osu.Game.Tests.Beatmaps.IO;
using osu.Game.Tests.Visual;

namespace osu.Game.Tests.Database
{
    [HeadlessTest]
    public partial class BackgroundDataStoreProcessorTests : OsuTestScene, ILocalUserPlayInfo
    {
        public IBindable<LocalUserPlayingState> PlayingState => isPlaying;

        private readonly Bindable<LocalUserPlayingState> isPlaying = new Bindable<LocalUserPlayingState>();

        [Resolved]
        private OsuConfigManager config { get; set; } = null!;

        private readonly Mock<INotificationOverlay> notificationOverlay = new Mock<INotificationOverlay>();

        private TestLocalCachedBeatmapMetadataSource localMetadataSource = null!;

        private BeatmapSetInfo importedSet = null!;

        [BackgroundDependencyLoader]
        private void load(OsuGameBase osu)
        {
            importedSet = BeatmapImportHelper.LoadQuickOszIntoOsu(osu).GetResultSafely();
        }

        protected override IReadOnlyDependencyContainer CreateChildDependencies(IReadOnlyDependencyContainer parent)
        {
            var dependencies = new DependencyContainer(base.CreateChildDependencies(parent));

            dependencies.CacheAs<LocalCachedBeatmapMetadataSource>(localMetadataSource = new TestLocalCachedBeatmapMetadataSource(LocalStorage));
            dependencies.CacheAs(notificationOverlay.Object);

            return dependencies;
        }

        [SetUpSteps]
        public void SetUpSteps()
        {
            AddStep("Set not playing", () => isPlaying.Value = LocalUserPlayingState.NotPlaying);
            AddStep("Reset metadata source", () =>
            {
                localMetadataSource.Reset();
                notificationOverlay.Invocations.Clear();
                config.SetValue(OsuSetting.LastOnlineTagsPopulation, (DateTime?)null);
                config.SetValue(OsuSetting.LastOnlineSubmissionDatesPopulation, (DateTime?)null);
            });
        }

        [Test]
        public void TestDifficultyProcessing()
        {
            AddAssert("Difficulty is initially set", () =>
            {
                return Realm.Run(r =>
                {
                    var beatmapSetInfo = r.Find<BeatmapSetInfo>(importedSet.ID)!;
                    return beatmapSetInfo.Beatmaps.All(b => b.StarRating > 0);
                });
            });

            AddStep("Reset difficulty", () =>
            {
                Realm.Write(r =>
                {
                    var beatmapSetInfo = r.Find<BeatmapSetInfo>(importedSet.ID)!;
                    foreach (var b in beatmapSetInfo.Beatmaps)
                        b.StarRating = -1;
                });
            });

            TestBackgroundDataStoreProcessor processor = null!;
            AddStep("Run background processor", () => Add(processor = new TestBackgroundDataStoreProcessor()));
            AddUntilStep("Wait for completion", () => processor.Completed);

            AddAssert("Difficulties repopulated", () =>
            {
                return Realm.Run(r =>
                {
                    var beatmapSetInfo = r.Find<BeatmapSetInfo>(importedSet.ID)!;
                    return beatmapSetInfo.Beatmaps.All(b => b.StarRating > 0);
                });
            });
        }

        [Test]
        public void TestDifficultyProcessingWhilePlaying()
        {
            AddAssert("Difficulty is initially set", () =>
            {
                return Realm.Run(r =>
                {
                    var beatmapSetInfo = r.Find<BeatmapSetInfo>(importedSet.ID)!;
                    return beatmapSetInfo.Beatmaps.All(b => b.StarRating > 0);
                });
            });

            AddStep("Set playing", () => isPlaying.Value = LocalUserPlayingState.Playing);

            AddStep("Reset difficulty", () =>
            {
                Realm.Write(r =>
                {
                    var beatmapSetInfo = r.Find<BeatmapSetInfo>(importedSet.ID)!;
                    foreach (var b in beatmapSetInfo.Beatmaps)
                        b.StarRating = -1;
                });
            });

            TestBackgroundDataStoreProcessor processor = null!;
            AddStep("Run background processor", () => Add(processor = new TestBackgroundDataStoreProcessor()));

            AddWaitStep("wait some", 500);
            AddAssert("Difficulty still not populated", () =>
            {
                return Realm.Run(r =>
                {
                    var beatmapSetInfo = r.Find<BeatmapSetInfo>(importedSet.ID)!;
                    return beatmapSetInfo.Beatmaps.All(b => b.StarRating == -1);
                });
            });

            AddStep("Set not playing", () => isPlaying.Value = LocalUserPlayingState.NotPlaying);
            AddUntilStep("Wait for completion", () => processor.Completed);

            AddAssert("Difficulties repopulated", () =>
            {
                return Realm.Run(r =>
                {
                    var beatmapSetInfo = r.Find<BeatmapSetInfo>(importedSet.ID)!;
                    return beatmapSetInfo.Beatmaps.All(b => b.StarRating > 0);
                });
            });
        }

        [TestCase(30000001)]
        [TestCase(30000002)]
        [TestCase(30000003)]
        [TestCase(30000004)]
        [TestCase(30000005)]
        public void TestScoreUpgradeSuccess(int scoreVersion)
        {
            ScoreInfo scoreInfo = null!;

            AddStep("Add score which requires upgrade (and has beatmap)", () =>
            {
                Realm.Write(r =>
                {
                    r.Add(scoreInfo = new ScoreInfo(ruleset: r.All<RulesetInfo>().First(), beatmap: r.All<BeatmapInfo>().First())
                    {
                        TotalScoreVersion = scoreVersion,
                        LegacyTotalScore = 123456,
                        IsLegacyScore = true,
                    });
                });
            });

            TestBackgroundDataStoreProcessor processor = null!;
            AddStep("Run background processor", () => Add(processor = new TestBackgroundDataStoreProcessor()));
            AddUntilStep("Wait for completion", () => processor.Completed);

            AddAssert("Score version upgraded", () => readScore(scoreInfo, s => s.TotalScoreVersion), () => Is.EqualTo(LegacyScoreEncoder.LATEST_VERSION));
            AddAssert("Score not marked as failed", () => readScore(scoreInfo, s => s.BackgroundReprocessingFailed), () => Is.False);
        }

        [TestCase(30000002)]
        [TestCase(30000013)]
        public void TestScoreUpgradeFailed(int scoreVersion)
        {
            ScoreInfo scoreInfo = null!;

            AddStep("Add score which requires upgrade (but has no beatmap)", () =>
            {
                Realm.Write(r =>
                {
                    r.Add(scoreInfo = new ScoreInfo(ruleset: r.All<RulesetInfo>().First(), beatmap: new BeatmapInfo
                    {
                        BeatmapSet = new BeatmapSetInfo(),
                        Ruleset = r.All<RulesetInfo>().First(),
                    })
                    {
                        TotalScoreVersion = scoreVersion,
                        IsLegacyScore = true,
                    });
                });
            });

            TestBackgroundDataStoreProcessor processor = null!;
            AddStep("Run background processor", () => Add(processor = new TestBackgroundDataStoreProcessor()));
            AddUntilStep("Wait for completion", () => processor.Completed);

            AddAssert("Score marked as failed", () => readScore(scoreInfo, s => s.BackgroundReprocessingFailed), () => Is.True);
            AddAssert("Score version not upgraded", () => readScore(scoreInfo, s => s.TotalScoreVersion), () => Is.EqualTo(scoreVersion));
        }

        [Test]
        [FlakyTest]
        public void TestCustomRulesetScoreNotSubjectToUpgrades([Values] bool available)
        {
            RulesetInfo rulesetInfo = null!;
            ScoreInfo scoreInfo = null!;
            TestBackgroundDataStoreProcessor processor = null!;

            AddStep("Add unavailable ruleset", () => Realm.Write(r => r.Add(rulesetInfo = new RulesetInfo
            {
                ShortName = Guid.NewGuid().ToString(),
                Available = available
            })));

            AddStep("Add score for unavailable ruleset", () => Realm.Write(r => r.Add(scoreInfo = new ScoreInfo(
                ruleset: rulesetInfo,
                beatmap: r.All<BeatmapInfo>().First())
            {
                TotalScoreVersion = 30000001
            })));

            AddStep("Run background processor", () => Add(processor = new TestBackgroundDataStoreProcessor()));
            AddUntilStep("Wait for completion", () => processor.Completed);

            AddAssert("Score not marked as failed", () => readScore(scoreInfo, s => s.BackgroundReprocessingFailed), () => Is.False);
            AddAssert("Score version not upgraded", () => readScore(scoreInfo, s => s.TotalScoreVersion), () => Is.EqualTo(30000001));
        }

        [Test]
        public void TestModMultiplierUpgrade()
        {
            ScoreInfo scoreInfo = null!;

            AddStep("Add score which requires upgrade (and has beatmap)", () =>
            {
                Realm.Write(r =>
                {
                    r.Add(scoreInfo = new ScoreInfo(ruleset: r.All<RulesetInfo>().First(), beatmap: r.All<BeatmapInfo>().First())
                    {
                        TotalScoreVersion = 30000016,
                        TotalScore = 1_040_000,
                        TotalScoreWithoutMods = 1_000_000,
                        Mods = [new OsuModDoubleTime { SpeedChange = { Value = 1.25 } }]
                    });
                });
            });

            TestBackgroundDataStoreProcessor processor = null!;
            AddStep("Run background processor", () => Add(processor = new TestBackgroundDataStoreProcessor()));
            AddUntilStep("Wait for completion", () => processor.Completed);

            AddAssert("Score version upgraded", () => readScore(scoreInfo, s => s.TotalScoreVersion), () => Is.EqualTo(LegacyScoreEncoder.LATEST_VERSION));
            AddAssert("Total score corrected", () => readScore(scoreInfo, s => s.TotalScore), () => Is.EqualTo(1_082_000));
            AddAssert("Score not marked as failed", () => readScore(scoreInfo, s => s.BackgroundReprocessingFailed), () => Is.False);
        }

        [Test]
        public void TestMissingSubmissionAndRankDatesSkippedWhenNotFoundInLocalCache()
        {
            DateTime cacheFetchDate = new DateTime(2026, 12, 24);

            AddStep("Prepare metadata source", () =>
            {
                localMetadataSource.IsAvailable = true;
                localMetadataSource.CacheFetchDate = cacheFetchDate;
                config.SetValue(OsuSetting.LastOnlineTagsPopulation, (DateTime?)cacheFetchDate);
            });

            var beatmapSetIds = addRankedBeatmapSetsWithoutDates(10);

            TestBackgroundDataStoreProcessor processor = null!;
            AddStep("Run background processor", () => Add(processor = new TestBackgroundDataStoreProcessor()));
            AddUntilStep("Wait for completion", () => processor.Completed);

            AddAssert("Submission and rank dates remain unset", () => Realm.Run(r =>
            {
                r.Refresh();
                return beatmapSetIds.All(id =>
                {
                    var set = r.Find<BeatmapSetInfo>(id);
                    return set != null && set.DateSubmitted == null && set.DateRanked == null;
                });
            }));

            AddAssert("Lookups were attempted", () => localMetadataSource.LookupCount, () => Is.GreaterThanOrEqualTo(10));
            AddAssert("No submission date notifications were posted", () => submissionDateNotifications().Length, () => Is.Zero);
            AddAssert("Checked cache date recorded", () => config.Get<DateTime?>(OsuSetting.LastOnlineSubmissionDatesPopulation), () => Is.EqualTo(cacheFetchDate));
        }

        [Test]
        public void TestMissingSubmissionAndRankDatesBackPopulated()
        {
            DateTime cacheFetchDate = new DateTime(2026, 12, 24);
            DateTimeOffset dateSubmitted = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);
            DateTimeOffset dateRanked = new DateTimeOffset(2026, 2, 3, 4, 5, 6, TimeSpan.Zero);

            AddStep("Prepare metadata source", () =>
            {
                localMetadataSource.IsAvailable = true;
                localMetadataSource.CacheFetchDate = cacheFetchDate;
                localMetadataSource.Lookup = _ => new OnlineBeatmapMetadata
                {
                    BeatmapID = 1,
                    BeatmapSetID = 1,
                    BeatmapStatus = BeatmapOnlineStatus.Ranked,
                    BeatmapSetStatus = BeatmapOnlineStatus.Ranked,
                    DateSubmitted = dateSubmitted,
                    DateRanked = dateRanked,
                };
                config.SetValue(OsuSetting.LastOnlineTagsPopulation, (DateTime?)cacheFetchDate);
            });

            var beatmapSetIds = addRankedBeatmapSetsWithoutDates(10);

            TestBackgroundDataStoreProcessor processor = null!;
            AddStep("Run background processor", () => Add(processor = new TestBackgroundDataStoreProcessor()));
            AddUntilStep("Wait for completion", () => processor.Completed);

            AddAssert("Submission and rank dates populated", () => Realm.Run(r =>
            {
                r.Refresh();
                return beatmapSetIds.All(id =>
                {
                    var set = r.Find<BeatmapSetInfo>(id);
                    return set != null && set.DateSubmitted == dateSubmitted && set.DateRanked == dateRanked;
                });
            }));

            AddAssert("Single completed submission date notification posted", () =>
            {
                var posted = submissionDateNotifications();
                return posted.Length == 1 && posted[0].State == ProgressNotificationState.Completed;
            });

            AddAssert("Checked cache date recorded", () => config.Get<DateTime?>(OsuSetting.LastOnlineSubmissionDatesPopulation), () => Is.EqualTo(cacheFetchDate));
        }

        [Test]
        public void TestMissingSubmissionAndRankDatesNotRequeriedUntilCacheRefreshed()
        {
            DateTime cacheFetchDate = new DateTime(2026, 12, 24);

            AddStep("Prepare metadata source", () =>
            {
                localMetadataSource.IsAvailable = true;
                localMetadataSource.CacheFetchDate = cacheFetchDate;
                config.SetValue(OsuSetting.LastOnlineTagsPopulation, (DateTime?)cacheFetchDate);
            });

            var beatmapSetIds = addRankedBeatmapSetsWithoutDates(1);

            TestBackgroundDataStoreProcessor firstRun = null!;
            AddStep("Run background processor", () => Add(firstRun = new TestBackgroundDataStoreProcessor()));
            AddUntilStep("Wait for first run completion", () => firstRun.Completed);

            AddAssert("Lookup was attempted", () => localMetadataSource.LookupCount, () => Is.GreaterThanOrEqualTo(1));
            AddAssert("Checked cache date recorded", () => config.Get<DateTime?>(OsuSetting.LastOnlineSubmissionDatesPopulation), () => Is.EqualTo(cacheFetchDate));

            AddStep("Reset lookup count", () => localMetadataSource.ResetLookupCount());

            TestBackgroundDataStoreProcessor secondRun = null!;
            AddStep("Run background processor again", () => Add(secondRun = new TestBackgroundDataStoreProcessor()));
            AddUntilStep("Wait for second run completion", () => secondRun.Completed);

            AddAssert("No lookups were attempted on second run", () => localMetadataSource.LookupCount, () => Is.Zero);
            AddAssert("Submission and rank dates remain unset", () => Realm.Run(r =>
            {
                r.Refresh();
                return beatmapSetIds.All(id =>
                {
                    var set = r.Find<BeatmapSetInfo>(id);
                    return set != null && set.DateSubmitted == null && set.DateRanked == null;
                });
            }));
        }

        private ProgressNotification[] submissionDateNotifications() => notificationOverlay.Invocations
                                                                                           .Where(i => i.Method.Name == nameof(INotificationOverlay.Post))
                                                                                           .Select(i => i.Arguments[0])
                                                                                           .OfType<ProgressNotification>()
                                                                                           .Where(n => n.CompletionText.ToString().Contains(NotificationsStrings.SubmissionDatesPopulated.ToString(), StringComparison.Ordinal))
                                                                                           .ToArray();

        private List<Guid> addRankedBeatmapSetsWithoutDates(int count)
        {
            List<Guid> ids = new List<Guid>();

            AddStep($"Add {count} ranked beatmap sets with missing submission/rank dates", () =>
            {
                Realm.Write(r =>
                {
                    RulesetInfo ruleset = r.All<RulesetInfo>().First();

                    for (int i = 0; i < count; i++)
                    {
                        var metadata = new BeatmapMetadata
                        {
                            Artist = "Test Artist",
                            Title = $"Test Beatmap {i}",
                            Author = { Username = "TestUser" },
                        };

                        var beatmap = new BeatmapInfo(ruleset, new BeatmapDifficulty(), metadata)
                        {
                            DifficultyName = "Test Difficulty",
                            Status = BeatmapOnlineStatus.Ranked,
                            StarRating = 0,
                            TotalObjectCount = 0,
                            EndTimeObjectCount = 0,
                        };

                        var set = new BeatmapSetInfo(new[] { beatmap })
                        {
                            OnlineID = 1_000_000 + ids.Count + i,
                            Status = BeatmapOnlineStatus.Ranked,
                        };

                        r.Add(set);
                        ids.Add(set.ID);
                    }
                });
            });

            return ids;
        }

        /// <summary>
        /// Reads a value from the latest state of the given score.
        /// The processor writes from a background thread, so the update thread's realm is refreshed first to not observe a stale snapshot.
        /// </summary>
        private T readScore<T>(ScoreInfo scoreInfo, Func<ScoreInfo, T> read) => Realm.Run(r =>
        {
            r.Refresh();
            return read(r.Find<ScoreInfo>(scoreInfo.ID)!);
        });

        public partial class TestBackgroundDataStoreProcessor : BackgroundDataStoreProcessor
        {
            protected override int TimeToSleepDuringGameplay => 10;

            protected override bool SkipProcessing => false;

            public bool Completed => ProcessingTask.IsCompleted;
        }

        private class TestLocalCachedBeatmapMetadataSource : LocalCachedBeatmapMetadataSource
        {
            public bool IsAvailable { get; set; }

            public DateTime? CacheFetchDate { get; set; }

            public Func<BeatmapInfo, OnlineBeatmapMetadata?>? Lookup { get; set; }

            public int LookupCount { get; private set; }

            public TestLocalCachedBeatmapMetadataSource(Storage storage)
                : base(storage)
            {
            }

            public override bool Available => IsAvailable;

            public override DateTime? GetCacheFetchDate() => CacheFetchDate;

            public override bool IsAtLeastVersion(int version) => true;

            public override bool TryLookup(BeatmapInfo beatmapInfo, [NotNullWhen(true)] out OnlineBeatmapMetadata? onlineMetadata)
            {
                LookupCount++;
                onlineMetadata = Lookup?.Invoke(beatmapInfo);
                return onlineMetadata != null;
            }

            public void ResetLookupCount() => LookupCount = 0;

            public void Reset()
            {
                IsAvailable = false;
                CacheFetchDate = null;
                Lookup = null;
                LookupCount = 0;
            }
        }
    }
}
