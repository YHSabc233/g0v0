// Copyright (c) ppy Pty Ltd <contact@ppy.sh> & GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE & LICENCE-OSU file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using NUnit.Framework.Legacy;
using osu.Framework.Bindables;
using osu.Framework.Extensions;
using osu.Game.Beatmaps;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Catch;
using osu.Game.Rulesets.Difficulty;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Osu;
using osu.Game.Rulesets.Osu.Beatmaps;
using osu.Game.Rulesets.Osu.Difficulty;
using osu.Game.Rulesets.Osu.UI;
using osu.Game.Rulesets.UI;

namespace osu.Game.Tests.Database
{
    public class RulesetStoreTests : RealmTest
    {
        [Test]
        public void TestInstallRulesetPackage()
        {
            RunTestWithRealm((realm, storage) =>
            {
                using var rulesets = new RealmRulesetStore(realm, storage);
                var rulesetStorage = storage.GetStorageForDirectory(@"rulesets");

                // stands in for a downloaded ruleset package.
                string package = typeof(OsuRuleset).Assembly.Location;
                string hash;
                using (var stream = File.OpenRead(package))
                    hash = stream.ComputeMD5Hash();

                Assert.That(rulesets.TryInstallRulesetPackage(package, @"0123456789abcdef0123456789abcdef"), Is.False, "a package not matching the published hash must be rejected");
                Assert.That(rulesetStorage.Exists(@"osu.Game.Rulesets.Osu.dll"), Is.False);
                Assert.That(rulesetStorage.Exists(@".pending.json"), Is.False);

                Assert.That(rulesets.TryInstallRulesetPackage(typeof(OsuGameBase).Assembly.Location), Is.False, "an assembly which is not named like a ruleset must be rejected");
                Assert.That(rulesetStorage.Exists(@".pending.json"), Is.False);

                // user rulesets are only discovered by a file name matching the assembly name. installation is staged and
                // applied on the next launch, so the already installed assemblies are never overwritten in place.
                Assert.That(rulesets.TryInstallRulesetPackage(package, hash), Is.True);
                Assert.That(rulesetStorage.Exists(@"osu.Game.Rulesets.Osu.dll"), Is.False, "the assembly must be staged until the next launch");
                Assert.That(rulesetStorage.Exists(@".pending.json"), Is.True);
                Assert.That(rulesetStorage.ExistsDirectory(@".staging"), Is.True);

                using var nextLaunch = new RealmRulesetStore(realm, storage);
                Assert.That(rulesetStorage.Exists(@"osu.Game.Rulesets.Osu.dll"), Is.True);
                Assert.That(rulesetStorage.Exists(@".pending.json"), Is.False);
                Assert.That(rulesetStorage.GetFiles(@".staging").Any(), Is.False, "staging directories must be cleaned up after applying");

                // an update stages the new copy and replaces the installed one on the next launch.
                Assert.That(rulesets.TryInstallRulesetPackage(package, hash), Is.True);
                Assert.That(rulesetStorage.Exists(@".pending.json"), Is.True);

                using var nextLaunch2 = new RealmRulesetStore(realm, storage);
                Assert.That(rulesetStorage.Exists(@"osu.Game.Rulesets.Osu.dll"), Is.True);
                Assert.That(rulesetStorage.Exists(@".pending.json"), Is.False);
                Assert.That(rulesetStorage.Exists(@"osu.Game.Rulesets.Osu.dll.old"), Is.False, "replaced assemblies must be cleaned up after a successful launch");
            });
        }

        [Test]
        public void TestInstallRulesetResourcePackage()
        {
            RunTestWithRealm((realm, storage) =>
            {
                using var rulesets = new RealmRulesetStore(realm, storage);
                var rulesetStorage = storage.GetStorageForDirectory(@"rulesets");

                byte[] mainAssembly = File.ReadAllBytes(typeof(OsuRuleset).Assembly.Location);
                string mainHash;
                using (var stream = File.OpenRead(typeof(OsuRuleset).Assembly.Location))
                    mainHash = stream.ComputeMD5Hash();

                byte[] zhSatellite = { (byte)'M', (byte)'Z', 1, 2, 3 };
                byte[] jpSatellite = { (byte)'M', (byte)'Z', 4, 5, 6, 7 };

                string package = createTempPackagePath();
                createResourcePackage(package, @"osu", @"osu.Game.Rulesets.Osu", @"2026.1219.0", mainAssembly,
                    new Dictionary<string, byte[]> { [@"zh-Hans"] = zhSatellite });
                byte[] packageBytes = File.ReadAllBytes(package);
                string packageSha256 = sha256(packageBytes);

                try
                {
                    Assert.That(rulesets.TryInstallRulesetPackage(package, mainHash, new string('0', 64)), Is.False, "a package not matching the published sha256 must be rejected");
                    Assert.That(rulesetStorage.Exists(@".pending.json"), Is.False);
                    Assert.That(rulesets.TryInstallRulesetPackage(package, new string('0', 32), packageSha256), Is.False, "a main assembly not matching the published hash must be rejected");
                    Assert.That(rulesetStorage.Exists(@".pending.json"), Is.False);

                    Assert.That(rulesets.TryInstallRulesetPackage(package, mainHash, packageSha256), Is.True);
                    Assert.That(rulesetStorage.Exists(@"osu.Game.Rulesets.Osu.dll"), Is.False, "package contents must be staged until the next launch");
                    Assert.That(rulesetStorage.Exists(@"zh-Hans/osu.Game.Rulesets.Osu.resources.dll"), Is.False);
                    Assert.That(rulesetStorage.Exists(@".pending.json"), Is.True);

                    using (var nextLaunch = new RealmRulesetStore(realm, storage))
                    {
                        Assert.That(rulesetStorage.Exists(@"osu.Game.Rulesets.Osu.dll"), Is.True);
                        Assert.That(rulesetStorage.Exists(@"zh-Hans/osu.Game.Rulesets.Osu.resources.dll"), Is.True);
                        Assert.That(rulesetStorage.Exists(@".pending.json"), Is.False);
                    }

                    CollectionAssert.AreEqual(mainAssembly, readStorageBytes(rulesetStorage, @"osu.Game.Rulesets.Osu.dll"));
                    CollectionAssert.AreEqual(zhSatellite, readStorageBytes(rulesetStorage, @"zh-Hans/osu.Game.Rulesets.Osu.resources.dll"));

                    // a package no longer shipping a culture must have its stale satellite assemblies moved out of the way.
                    createResourcePackage(package, @"osu", @"osu.Game.Rulesets.Osu", @"2026.1220.0", mainAssembly,
                        new Dictionary<string, byte[]> { [@"ja"] = jpSatellite });
                    packageSha256 = sha256(File.ReadAllBytes(package));

                    Assert.That(rulesets.TryInstallRulesetPackage(package, mainHash, packageSha256), Is.True);

                    using (var nextLaunch = new RealmRulesetStore(realm, storage))
                    {
                        Assert.That(rulesetStorage.Exists(@"ja/osu.Game.Rulesets.Osu.resources.dll"), Is.True);
                        Assert.That(rulesetStorage.Exists(@"zh-Hans/osu.Game.Rulesets.Osu.resources.dll"), Is.False, "satellites of a removed culture must not remain installed");
                        Assert.That(rulesetStorage.Exists(@".pending.json"), Is.False);
                    }

                    CollectionAssert.AreEqual(jpSatellite, readStorageBytes(rulesetStorage, @"ja/osu.Game.Rulesets.Osu.resources.dll"));
                }
                finally
                {
                    File.Delete(package);
                }
            });
        }

        [Test]
        public void TestInstallResourcePackageRejectsInvalidArchives()
        {
            RunTestWithRealm((realm, storage) =>
            {
                using var rulesets = new RealmRulesetStore(realm, storage);
                var rulesetStorage = storage.GetStorageForDirectory(@"rulesets");

                byte[] mainAssembly = File.ReadAllBytes(typeof(OsuRuleset).Assembly.Location);
                string mainHash;
                using (var stream = File.OpenRead(typeof(OsuRuleset).Assembly.Location))
                    mainHash = stream.ComputeMD5Hash();

                byte[] satellite = { (byte)'M', (byte)'Z', 1, 2, 3 };

                // an extra file which is not part of the manifest.
                string package = createTempPackagePath();

                try
                {
                    createResourcePackage(package, @"osu", @"osu.Game.Rulesets.Osu", @"2026.1219.0", mainAssembly,
                        new Dictionary<string, byte[]> { [@"zh-Hans"] = satellite }, extraEntries: new Dictionary<string, byte[]> { [@"evil.txt"] = new byte[] { 1 } });

                    Assert.That(rulesets.TryInstallRulesetPackage(package, mainHash), Is.False, "packages with unlisted entries must be rejected");
                    Assert.That(rulesetStorage.Exists(@".pending.json"), Is.False);
                    Assert.That(rulesetStorage.GetFiles(@".staging").Any(), Is.False, "rejected packages must not leave staging files behind");

                    // a path traversal entry.
                    createResourcePackage(package, @"osu", @"osu.Game.Rulesets.Osu", @"2026.1219.0", mainAssembly,
                        new Dictionary<string, byte[]>(), extraEntries: new Dictionary<string, byte[]> { [@"../escaped.dll"] = satellite });

                    Assert.That(rulesets.TryInstallRulesetPackage(package, mainHash), Is.False, "packages with unsafe entry paths must be rejected");
                    Assert.That(File.Exists(storage.GetFullPath(@"escaped.dll")), Is.False);
                    Assert.That(rulesetStorage.Exists(@".pending.json"), Is.False);

                    // a manifest whose version/assembly does not match the package content.
                    createResourcePackage(package, @"osu", @"osu.Game.Rulesets.Man", @"2026.1219.0", mainAssembly,
                        new Dictionary<string, byte[]>());

                    Assert.That(rulesets.TryInstallRulesetPackage(package, mainHash), Is.False, "a package for a different assembly must be rejected");
                    Assert.That(rulesetStorage.Exists(@".pending.json"), Is.False);

                    // a resource whose content does not match the manifest hash.
                    using (var stream = File.Create(package))
                    using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, true))
                    {
                        var manifest = new JObject
                        {
                            ["schemaVersion"] = 1,
                            ["rulesetId"] = @"osu",
                            ["assemblyName"] = @"osu.Game.Rulesets.Osu",
                            ["version"] = @"2026.1219.0",
                            ["mainAssembly"] = new JObject
                            {
                                ["path"] = @"osu.Game.Rulesets.Osu.dll",
                                ["size"] = mainAssembly.Length,
                                ["sha256"] = sha256(mainAssembly),
                            },
                            ["resources"] = new JArray(new JObject
                            {
                                ["path"] = @"zh-Hans/osu.Game.Rulesets.Osu.resources.dll",
                                ["culture"] = @"zh-Hans",
                                ["size"] = satellite.Length,
                                ["sha256"] = new string('a', 64),
                            }),
                        };

                        writeZipEntry(archive, @"osu.Game.Rulesets.Osu.dll", mainAssembly);
                        writeZipEntry(archive, @"zh-Hans/osu.Game.Rulesets.Osu.resources.dll", satellite);
                        writeZipEntry(archive, @"manifest.json", Encoding.UTF8.GetBytes(manifest.ToString(Formatting.None)));
                    }

                    Assert.That(rulesets.TryInstallRulesetPackage(package, mainHash), Is.False, "a resource not matching its manifest hash must be rejected");
                    Assert.That(rulesetStorage.Exists(@".pending.json"), Is.False);
                }
                finally
                {
                    File.Delete(package);
                }
            });
        }

        [Test]
        public void TestTamperedPendingUpdateIsDiscarded()
        {
            RunTestWithRealm((realm, storage) =>
            {
                using var rulesets = new RealmRulesetStore(realm, storage);
                var rulesetStorage = storage.GetStorageForDirectory(@"rulesets");

                string package = typeof(OsuRuleset).Assembly.Location;
                string hash;
                using (var stream = File.OpenRead(package))
                    hash = stream.ComputeMD5Hash();

                Assert.That(rulesets.TryInstallRulesetPackage(package, hash), Is.True);

                string stagingDirectory = rulesetStorage.GetDirectories(@".staging").Single();
                string stagedFile = rulesetStorage.GetFiles(stagingDirectory, @"*.dll").Single();
                using (var stream = rulesetStorage.GetStream(stagedFile, FileAccess.Write, FileMode.Create))
                    stream.WriteByte(0x42);

                using var nextLaunch = new RealmRulesetStore(realm, storage);

                Assert.That(rulesetStorage.Exists(@"osu.Game.Rulesets.Osu.dll"), Is.False, "a tampered staged file must not be installed");
                Assert.That(rulesetStorage.Exists(@".pending.json"), Is.False, "an invalid pending update must be discarded");
                Assert.That(rulesetStorage.GetFiles(@".staging").Any(), Is.False);
            });
        }

        private static string createTempPackagePath()
            => Path.Combine(Path.GetTempPath(), $"osu-ruleset-package-{Guid.NewGuid():N}.zip");

        private static string sha256(byte[] data) => Convert.ToHexStringLower(SHA256.HashData(data));

        private static byte[] readStorageBytes(osu.Framework.Platform.Storage storage, string path)
        {
            using var stream = storage.GetStream(path);
            using var memory = new MemoryStream();
            stream.CopyTo(memory);
            return memory.ToArray();
        }

        private static void writeZipEntry(ZipArchive archive, string path, byte[] contents)
        {
            var entry = archive.CreateEntry(path);
            using var stream = entry.Open();
            stream.Write(contents, 0, contents.Length);
        }

        private static void createResourcePackage(
            string path,
            string rulesetId,
            string assemblyName,
            string version,
            byte[] mainAssembly,
            IReadOnlyDictionary<string, byte[]> resources,
            IReadOnlyDictionary<string, byte[]>? extraEntries = null)
        {
            var manifest = new JObject
            {
                ["schemaVersion"] = 1,
                ["rulesetId"] = rulesetId,
                ["assemblyName"] = assemblyName,
                ["version"] = version,
                ["mainAssembly"] = new JObject
                {
                    ["path"] = $@"{assemblyName}.dll",
                    ["size"] = mainAssembly.Length,
                    ["sha256"] = sha256(mainAssembly),
                },
                ["resources"] = new JArray(resources.Select(kv => (object)new JObject
                {
                    ["path"] = $@"{kv.Key}/{assemblyName}.resources.dll",
                    ["culture"] = kv.Key,
                    ["size"] = kv.Value.Length,
                    ["sha256"] = sha256(kv.Value),
                }).ToArray()),
            };

            using var stream = File.Create(path);
            using var archive = new ZipArchive(stream, ZipArchiveMode.Create);

            writeZipEntry(archive, $@"{assemblyName}.dll", mainAssembly);

            foreach (var (culture, contents) in resources)
                writeZipEntry(archive, $@"{culture}/{assemblyName}.resources.dll", contents);

            if (extraEntries != null)
            {
                foreach (var (entryPath, contents) in extraEntries)
                    writeZipEntry(archive, entryPath, contents);
            }

            writeZipEntry(archive, @"manifest.json", Encoding.UTF8.GetBytes(manifest.ToString(Formatting.None)));
        }

        [Test]
        public void TestCreateStore()
        {
            RunTestWithRealm((realm, storage) =>
            {
                using var rulesets = new RealmRulesetStore(realm, storage);

                ClassicAssert.AreEqual(4, rulesets.AvailableRulesets.Count());
                ClassicAssert.AreEqual(4, realm.Realm.All<RulesetInfo>().Count());
            });
        }

        [Test]
        public void TestCreateStoreTwiceDoesntAddRulesetsAgain()
        {
            RunTestWithRealm((realm, storage) =>
            {
                using var rulesets = new RealmRulesetStore(realm, storage);
                using var rulesets2 = new RealmRulesetStore(realm, storage);

                ClassicAssert.AreEqual(4, rulesets.AvailableRulesets.Count());
                ClassicAssert.AreEqual(4, rulesets2.AvailableRulesets.Count());

                ClassicAssert.AreEqual(rulesets.AvailableRulesets.First(), rulesets2.AvailableRulesets.First());
                ClassicAssert.AreEqual(4, realm.Realm.All<RulesetInfo>().Count());
            });
        }

        [Test]
        public void TestRetrievedRulesetsAreDetached()
        {
            RunTestWithRealm((realm, storage) =>
            {
                using var rulesets = new RealmRulesetStore(realm, storage);

                ClassicAssert.False(rulesets.AvailableRulesets.First().IsManaged);
                ClassicAssert.False(rulesets.GetRuleset(0)?.IsManaged);
                ClassicAssert.False(rulesets.GetRuleset("mania")?.IsManaged);
            });
        }

        [Test]
        public void TestRulesetThrowingOnMethods()
        {
            RunTestWithRealm((realm, storage) =>
            {
                LoadTestRuleset.Version = Ruleset.CURRENT_RULESET_API_VERSION;
                LoadTestRuleset.HasImplementations = false;

                var ruleset = new LoadTestRuleset();
                string rulesetShortName = ruleset.RulesetInfo.ShortName;

                realm.Write(r => r.Add(new RulesetInfo(rulesetShortName, ruleset.RulesetInfo.Name, ruleset.RulesetInfo.InstantiationInfo, ruleset.RulesetInfo.OnlineID)
                {
                    Available = true,
                }));

                Assert.That(realm.Run(r => r.Find<RulesetInfo>(rulesetShortName)!.Available), Is.True);

                // Availability is updated on construction of a RealmRulesetStore
                using var _ = new RealmRulesetStore(realm, storage);

                Assert.That(realm.Run(r => r.Find<RulesetInfo>(rulesetShortName)!.Available), Is.False);
            });
        }

        [Test]
        public void TestOutdatedRulesetNotAvailable()
        {
            RunTestWithRealm((realm, storage) =>
            {
                LoadTestRuleset.Version = "2021.101.0";
                LoadTestRuleset.HasImplementations = true;

                var ruleset = new LoadTestRuleset();
                string rulesetShortName = ruleset.RulesetInfo.ShortName;

                realm.Write(r => r.Add(new RulesetInfo(rulesetShortName, ruleset.RulesetInfo.Name, ruleset.RulesetInfo.InstantiationInfo, ruleset.RulesetInfo.OnlineID)
                {
                    Available = true,
                }));

                Assert.That(realm.Run(r => r.Find<RulesetInfo>(rulesetShortName)!.Available), Is.True);

                // Availability is updated on construction of a RealmRulesetStore
                using var _ = new RealmRulesetStore(realm, storage);

                Assert.That(realm.Run(r => r.Find<RulesetInfo>(rulesetShortName)!.Available), Is.False);

                // Simulate the ruleset getting updated
                LoadTestRuleset.Version = Ruleset.CURRENT_RULESET_API_VERSION;
                using var __ = new RealmRulesetStore(realm, storage);

                Assert.That(realm.Run(r => r.Find<RulesetInfo>(rulesetShortName)!.Available), Is.True);
            });
        }

        [Test]
        public void TestFakedRulesetIdIsDetected()
        {
            RunTestWithRealm((realm, storage) =>
            {
                LoadTestRuleset.HasImplementations = true;
                LoadTestRuleset.Version = Ruleset.CURRENT_RULESET_API_VERSION;

                var ruleset = new LoadTestRuleset();
                string rulesetShortName = ruleset.RulesetInfo.ShortName;

                realm.Write(r => r.Add(new RulesetInfo(rulesetShortName, ruleset.RulesetInfo.Name, ruleset.RulesetInfo.InstantiationInfo, 0)
                {
                    Available = true,
                }));

                Assert.That(realm.Run(r => r.Find<RulesetInfo>(rulesetShortName)!.Available), Is.True);

                // Availability is updated on construction of a RealmRulesetStore
                using var _ = new RealmRulesetStore(realm, storage);

                Assert.That(realm.Run(r => r.Find<RulesetInfo>(rulesetShortName)!.Available), Is.False);
            });
        }

        [Test]
        public void TestMultipleRulesetWithSameOnlineIdsAreDetected()
        {
            RunTestWithRealm((realm, storage) =>
            {
                LoadTestRuleset.HasImplementations = true;
                LoadTestRuleset.Version = Ruleset.CURRENT_RULESET_API_VERSION;
                LoadTestRuleset.OnlineID = 2;

                var first = new LoadTestRuleset();
                var second = new CatchRuleset();

                realm.Write(r => r.Add(new RulesetInfo(first.ShortName, first.RulesetInfo.Name, first.RulesetInfo.InstantiationInfo, first.RulesetInfo.OnlineID)
                {
                    Available = true,
                }));
                realm.Write(r => r.Add(new RulesetInfo(second.ShortName, second.RulesetInfo.Name, second.RulesetInfo.InstantiationInfo, second.RulesetInfo.OnlineID)
                {
                    Available = true,
                }));

                Assert.That(realm.Run(r => r.Find<RulesetInfo>(first.ShortName)!.Available), Is.True);
                Assert.That(realm.Run(r => r.Find<RulesetInfo>(second.ShortName)!.Available), Is.True);

                // Availability is updated on construction of a RealmRulesetStore
                using var _ = new RealmRulesetStore(realm, storage);

                Assert.That(realm.Run(r => r.Find<RulesetInfo>(first.ShortName)!.Available), Is.False);
                Assert.That(realm.Run(r => r.Find<RulesetInfo>(second.ShortName)!.Available), Is.False);

                realm.Write(r => r.Remove(r.Find<RulesetInfo>(first.ShortName)!));

                using var __ = new RealmRulesetStore(realm, storage);

                Assert.That(realm.Run(r => r.Find<RulesetInfo>(second.ShortName)!.Available), Is.True);
            });
        }

        [Test]
        public void TestEventsRecordedForLoadedRulesets()
        {
            RunTestWithRealm((realm, storage) =>
            {
                using var rulesets = new RealmRulesetStore(realm, storage);

                var loadEvents = rulesets.Events.OfType<RulesetLoadEvent>().ToList();

                ClassicAssert.IsNotEmpty(loadEvents);

                foreach (var ev in loadEvents)
                {
                    ClassicAssert.IsNotNull(ev.Assembly);
                    ClassicAssert.IsNotNull(ev.RulesetInfo);
                    ClassicAssert.IsNotNull(ev.Location);
                }
            });
        }

        [Test]
        public void TestRulesetLoadFailureIsOnlyReportedOnce()
        {
            RunTestWithRealm((realm, storage) =>
            {
                var rulesetStorage = storage.GetStorageForDirectory(@"rulesets");

                // an assembly matching the user ruleset naming convention, but containing no ruleset type.
                File.Copy(typeof(BindableBool).Assembly.Location, rulesetStorage.GetFullPath(@"osu.Game.Rulesets.Broken.dll"), true);

                // a database entry for the above, as if it had been loaded successfully at some point.
                realm.Write(r => r.Add(new RulesetInfo(@"broken", @"Broken ruleset", typeof(BindableBool).AssemblyQualifiedName!, -1)
                {
                    Available = true,
                }));

                using var rulesets = new RealmRulesetStore(realm, storage);

                var errors = rulesets.Events.OfType<RulesetErrorEvent>().ToList();

                // the assembly scan reports the failure by assembly (i.e. file) name,
                // and the database consistency check should not report the same failure again by its display name.
                ClassicAssert.AreEqual(1, errors.Count);
                ClassicAssert.IsNull(errors.Single().RulesetInfo);
                ClassicAssert.IsNotNull(errors.Single().Assembly);
            });
        }

        private class LoadTestRuleset : Ruleset
        {
            public override string RulesetAPIVersionSupported => Version;

            public static bool HasImplementations = true;

            public static string Version { get; set; } = CURRENT_RULESET_API_VERSION;

            public static int OnlineID { get; set; } = -1;

            public LoadTestRuleset()
            {
                RulesetInfo.OnlineID = OnlineID;
            }

            public override IEnumerable<Mod> GetModsFor(ModType type)
            {
                if (!HasImplementations)
                    throw new NotImplementedException();

                return Array.Empty<Mod>();
            }

            public override DrawableRuleset CreateDrawableRulesetWith(IBeatmap beatmap, IReadOnlyList<Mod>? mods = null)
            {
                if (!HasImplementations)
                    throw new NotImplementedException();

                return new DrawableOsuRuleset(new OsuRuleset(), beatmap, mods);
            }

            public override IBeatmapConverter CreateBeatmapConverter(IBeatmap beatmap)
            {
                if (!HasImplementations)
                    throw new NotImplementedException();

                return new OsuBeatmapConverter(beatmap, new OsuRuleset());
            }

            public override DifficultyCalculator CreateDifficultyCalculator(IWorkingBeatmap beatmap)
            {
                if (!HasImplementations)
                    throw new NotImplementedException();

                return new OsuDifficultyCalculator(new OsuRuleset().RulesetInfo, beatmap);
            }

            public override string Description => "outdated ruleset";
            public override string ShortName => "ruleset-outdated";
        }
    }
}
