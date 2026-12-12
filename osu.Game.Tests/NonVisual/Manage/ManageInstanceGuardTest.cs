// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.IO;
using NUnit.Framework;
using osu.Game.IO;
using osu.Game.Screens.Manage;

namespace osu.Game.Tests.NonVisual.Manage
{
    [TestFixture]
    public class ManageInstanceGuardTest
    {
        private string installationPath = null!;

        [SetUp]
        public void SetUp()
        {
            installationPath = Path.Combine(Path.GetTempPath(), $@"g0v0-manage-{Guid.NewGuid():N}");
            Directory.CreateDirectory(installationPath);
            File.WriteAllText(LazerStorage.GetDatabasePath(installationPath), string.Empty);
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                Directory.Delete(installationPath, true);
            }
            catch (Exception)
            {
                // a leftover temporary directory is not worth failing a test over.
            }
        }

        [Test]
        public void TestRejectsInstallationWhoseDatabaseIsOpen()
        {
            // a database which is held open is exactly the case in which a second connection would be rejected, and in which
            // copying the file would show a snapshot of what is being written.
            using (new FileStream(LazerStorage.GetDatabasePath(installationPath), FileMode.Open, FileAccess.Read, FileShare.None))
            {
                ManageInstance? instance = ManageInstance.Create(ManageInstanceKind.Lazer, installationPath, out ManageInstanceValidationError error);

                Assert.That(instance, Is.Null);
                Assert.That(error, Is.EqualTo(ManageInstanceValidationError.DatabaseInUse));
            }
        }

        [Test]
        public void TestAcceptsInstallationWhoseDatabaseIsFree()
        {
            ManageInstance? instance = ManageInstance.Create(ManageInstanceKind.Lazer, installationPath, out ManageInstanceValidationError error);

            using (instance)
            {
                Assert.That(error, Is.EqualTo(ManageInstanceValidationError.None));
                Assert.That(instance, Is.Not.Null);
                Assert.That(instance!.IsRunning, Is.False);
            }
        }

        [Test]
        public void TestComparesDirectories()
        {
            Assert.That(ManageInstance.IsSameDirectory(installationPath, installationPath + Path.DirectorySeparatorChar), Is.True);
            Assert.That(ManageInstance.IsSameDirectory(installationPath, Path.Combine(installationPath, @".")), Is.True);
            Assert.That(ManageInstance.IsSameDirectory(installationPath, Path.Combine(installationPath, @"sub")), Is.False);
            Assert.That(ManageInstance.IsSameDirectory(installationPath, null), Is.False);
            Assert.That(ManageInstance.IsSameDirectory(string.Empty, installationPath), Is.False);
        }
    }
}
