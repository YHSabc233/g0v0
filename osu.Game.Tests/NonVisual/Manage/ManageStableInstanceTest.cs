// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using osu.Game.Screens.Manage;

namespace osu.Game.Tests.NonVisual.Manage
{
    [TestFixture]
    public class ManageStableInstanceTest
    {
        private string? installationPath;

        [TearDown]
        public void TearDown()
        {
            if (installationPath != null)
                Directory.Delete(installationPath, true);
        }

        [Test]
        public void TestValidatesInstallation()
        {
            installationPath = createInstallation();

            ManageInstance? instance = ManageInstance.Create(ManageInstanceKind.Stable, installationPath, out ManageInstanceValidationError error);

            Assert.That(error, Is.EqualTo(ManageInstanceValidationError.None));
            Assert.That(instance, Is.Not.Null);
            Assert.That(instance!.Kind, Is.EqualTo(ManageInstanceKind.Stable));

            instance.Dispose();

            ManageInstance? invalid = ManageInstance.Create(ManageInstanceKind.Stable, Path.Combine(installationPath, @"Songs"), out ManageInstanceValidationError invalidError);

            Assert.That(invalid, Is.Null);
            Assert.That(invalidError, Is.EqualTo(ManageInstanceValidationError.NotStable));
        }

        [Test]
        public async Task TestReadsBeatmaps()
        {
            installationPath = createInstallation();

            using ManageInstance instance = ManageInstance.Create(ManageInstanceKind.Stable, installationPath, out _)!;

            List<ManageBeatmapSetEntry> sets = await instance.LoadBeatmapSetsAsync(CancellationToken.None);

            Assert.That(sets, Has.Count.EqualTo(1));
            Assert.That(sets[0].OnlineID, Is.EqualTo(12345));
            Assert.That(sets[0].DisplayID, Is.EqualTo(@"12345"));
            Assert.That(sets[0].Title, Is.EqualTo(@"Test Song"));
            Assert.That(sets[0].Artist, Is.EqualTo(@"Test Artist"));
            Assert.That(sets[0].Difficulties, Has.Count.EqualTo(2));
            Assert.That(sets[0].Difficulties.Select(d => d.DifficultyName), Is.EquivalentTo(new[] { @"Easy", @"Hard" }));
            Assert.That(sets[0].Difficulties.All(d => d.RulesetShortName == @"mania"));

            List<ManageFile> files = await instance.GetFilesAsync(ManageContentType.Beatmaps, sets[0].Key, CancellationToken.None);

            Assert.That(files, Has.Count.EqualTo(2));
            Assert.That(files.All(f => f.Filename.EndsWith(@".osu", StringComparison.Ordinal)));
            Assert.That(files.All(f => f.Size > 0));
        }

        [Test]
        public async Task TestReadsIdentifierOfUnsubmittedBeatmaps()
        {
            installationPath = createInstallation();

            // osu!stable names the folder of a set after its identifier, but sets which were never submitted have no
            // identifier to name it after.
            Directory.CreateDirectory(Path.Combine(installationPath, @"Songs", @"98765 Numbered Folder"));
            writeBeatmap(Path.Combine(installationPath, @"Songs", @"98765 Numbered Folder", @"Test Artist - Test Song (Tester) [Easy].osu"), @"Easy", 11111, beatmapSetId: -1);

            Directory.CreateDirectory(Path.Combine(installationPath, @"Songs", @"Test Artist - Unsubmitted Song"));
            writeBeatmap(Path.Combine(installationPath, @"Songs", @"Test Artist - Unsubmitted Song", @"Test Artist - Test Song (Tester) [Hard].osu"), @"Hard", 22222, beatmapSetId: -1);

            using ManageInstance instance = ManageInstance.Create(ManageInstanceKind.Stable, installationPath, out _)!;

            List<ManageBeatmapSetEntry> sets = await instance.LoadBeatmapSetsAsync(CancellationToken.None);

            Assert.That(sets, Has.Count.EqualTo(3));
            Assert.That(sets.Single(s => s.Key == @"98765 Numbered Folder").DisplayID, Is.EqualTo(@"98765"));
            Assert.That(sets.Single(s => s.Key == @"Test Artist - Unsubmitted Song").DisplayID, Is.Empty);
        }

        [Test]
        public async Task TestReadsSkins()
        {
            installationPath = createInstallation();

            using ManageInstance instance = ManageInstance.Create(ManageInstanceKind.Stable, installationPath, out _)!;

            List<ManageSkinEntry> skins = await instance.LoadSkinsAsync(CancellationToken.None);

            Assert.That(skins, Has.Count.EqualTo(1));
            Assert.That(skins[0].Name, Is.EqualTo(@"Test Skin"));
            Assert.That(skins[0].Creator, Is.EqualTo(@"Tester"));
            Assert.That(skins[0].BuiltIn, Is.False);
        }

        [Test]
        public async Task TestSkipsSkinAlreadyInstalledAsArchive()
        {
            installationPath = createInstallation();
            string source = Path.Combine(installationPath, @"Skins", @"Test Skin");
            ZipFile.CreateFromDirectory(source, Path.Combine(installationPath, @"Skins", @"Renamed.osk"));
            byte[] ini = await File.ReadAllBytesAsync(Path.Combine(source, @"skin.ini"));
            Directory.Delete(source, true);

            using var instance = new StableManageInstance(installationPath);
            var duplicate = ManageTransferItem.ForSkin(new ManageSkinEntry { Key = @"duplicate", Name = @"Another Name" }, new List<ManageFile>
            {
                new ManageFile { Filename = @"skin.ini", Open = () => new MemoryStream(ini) },
            });
            var conflict = ManageTransferItem.ForSkin(new ManageSkinEntry { Key = @"conflict", Name = @"Test Skin" }, new List<ManageFile>
            {
                new ManageFile { Filename = @"skin.ini", Open = () => new MemoryStream(new byte[] { 1 }) },
            });

            var result = await instance.WriteAsync(new[] { duplicate, conflict }, null, CancellationToken.None);
            Assert.That(result.Written, Is.Zero);
            Assert.That(result.SkippedKeys, Is.EquivalentTo(new[] { duplicate.Key, conflict.Key }));
            Assert.That(result.ConflictKeys, Is.EqualTo(new[] { conflict.Key }));
        }

        [Test]
        public async Task TestRecognisesExistingAndPartiallyOverlappingBeatmapSets()
        {
            installationPath = createInstallation();
            using var instance = new StableManageInstance(installationPath);
            var existing = (await instance.LoadBeatmapSetsAsync(CancellationToken.None)).Single();
            var duplicate = ManageTransferItem.ForBeatmapSet(new ManageBeatmapSetEntry
            {
                Key = @"duplicate",
                Title = @"Different Folder",
                Difficulties = existing.Difficulties,
            }, new List<ManageFile>());
            var conflict = ManageTransferItem.ForBeatmapSet(new ManageBeatmapSetEntry
            {
                Key = @"conflict",
                Title = @"Different Version",
                Difficulties = new List<ManageDifficultyEntry> { existing.Difficulties[0], new ManageDifficultyEntry { MD5Hash = @"different" } },
            }, new List<ManageFile>());

            var result = await instance.WriteAsync(new[] { duplicate, conflict }, null, CancellationToken.None);
            Assert.That(result.Written, Is.Zero);
            Assert.That(result.SkippedKeys, Is.EquivalentTo(new[] { duplicate.Key, conflict.Key }));
            Assert.That(result.ConflictKeys, Is.EqualTo(new[] { conflict.Key }));
        }

        [Test]
        public async Task TestFailedCopyCanBeRetried()
        {
            installationPath = createInstallation();
            using ManageInstance instance = ManageInstance.Create(ManageInstanceKind.Stable, installationPath, out _)!;

            var item = new ManageTransferItem
            {
                Content = ManageContentType.Skins,
                Key = @"new-skin",
                Name = @"New Skin",
                Files = new List<ManageFile>
                {
                    new ManageFile { Filename = @"skin.ini", Open = () => new MemoryStream(new byte[] { 1 }) },
                    new ManageFile { Filename = @"missing.png", Open = () => throw new IOException() },
                },
            };

            ManageWriteResult result = await instance.WriteAsync(new[] { item }, null, CancellationToken.None);
            Assert.That(result.Failures, Has.Count.EqualTo(1));
            Assert.That(Directory.Exists(Path.Combine(installationPath, @"Skins", item.Name)), Is.False);

            item.Files.RemoveAt(1);
            result = await instance.WriteAsync(new[] { item }, null, CancellationToken.None);
            Assert.That(result.WrittenKeys, Is.EqualTo(new[] { item.Key }));
        }

        [Test]
        public async Task TestReadsSettings()
        {
            installationPath = createInstallation();

            File.WriteAllLines(Path.Combine(installationPath, @"osu!.tester.cfg"), new[]
            {
                @"[Graphics]",
                @"FrameSync = 2",
                @"ShowFPS = true",
            });

            using ManageInstance instance = ManageInstance.Create(ManageInstanceKind.Stable, installationPath, out _)!;

            List<ManageSettingEntry> settings = await instance.LoadSettingsAsync(CancellationToken.None);

            Assert.That(settings, Has.Count.EqualTo(2));
            Assert.That(settings.Single(s => s.Name == @"FrameSync").Value, Is.EqualTo(@"2"));
            Assert.That(settings.Single(s => s.Name == @"FrameSync").Type, Is.EqualTo(ManageSettingType.Number));
            Assert.That(settings.Single(s => s.Name == @"ShowFPS").Type, Is.EqualTo(ManageSettingType.Boolean));

            await instance.SetSettingValueAsync(settings.Single(s => s.Name == @"FrameSync"), @"4", CancellationToken.None);

            settings = await instance.LoadSettingsAsync(CancellationToken.None);
            Assert.That(settings.Single(s => s.Name == @"FrameSync").Value, Is.EqualTo(@"4"));
        }

        [Test]
        public async Task TestDeletesBeatmapSet()
        {
            installationPath = createInstallation();

            using ManageInstance instance = ManageInstance.Create(ManageInstanceKind.Stable, installationPath, out _)!;

            List<ManageBeatmapSetEntry> sets = await instance.LoadBeatmapSetsAsync(CancellationToken.None);

            await instance.DeleteAsync(ManageContentType.Beatmaps, new[] { sets[0].Key }, CancellationToken.None);

            Assert.That(await instance.LoadBeatmapSetsAsync(CancellationToken.None), Is.Empty);
        }

        private static string createInstallation()
        {
            string root = Path.Combine(Path.GetTempPath(), $@"g0v0-manage-test-{Guid.NewGuid():N}");

            Directory.CreateDirectory(Path.Combine(root, @"Songs", @"12345"));
            Directory.CreateDirectory(Path.Combine(root, @"Skins", @"Test Skin"));

            writeBeatmap(Path.Combine(root, @"Songs", @"12345", @"Test Artist - Test Song (Tester) [Easy].osu"), @"Easy", 67890);
            writeBeatmap(Path.Combine(root, @"Songs", @"12345", @"Test Artist - Test Song (Tester) [Hard].osu"), @"Hard", 67891);

            File.WriteAllText(Path.Combine(root, @"Skins", @"Test Skin", @"skin.ini"),
                "[General]" + Environment.NewLine
                         + "Name: Test Skin" + Environment.NewLine
                         + "Author: Tester" + Environment.NewLine);

            return root;
        }

        private static void writeBeatmap(string path, string difficultyName, int beatmapId, int beatmapSetId = 12345)
        {
            File.WriteAllLines(path, new[]
            {
                @"osu file format v14",
                string.Empty,
                @"[General]",
                @"Mode: 3",
                string.Empty,
                @"[Metadata]",
                @"Title:Test Song",
                @"Artist:Test Artist",
                @"Creator:Tester",
                $@"Version:{difficultyName}",
                $@"BeatmapSetID:{beatmapSetId}",
                $@"BeatmapID:{beatmapId}",
                string.Empty,
                @"[HitObjects]",
            });
        }
    }
}
