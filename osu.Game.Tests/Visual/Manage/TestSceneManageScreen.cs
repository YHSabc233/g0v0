// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.UserInterface;
using osu.Framework.Testing;
using osu.Game.Database;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.UserInterface;
using osu.Game.Graphics.UserInterface.PageSelector;
using osu.Game.Graphics.UserInterfaceV2;
using osu.Game.Localisation;
using osu.Game.Overlays;
using osu.Game.Overlays.Dialog;
using osu.Game.Screens.Manage;

namespace osu.Game.Tests.Visual.Manage
{
    public partial class TestSceneManageScreen : ScreenTestScene
    {
        [Cached(typeof(INotificationOverlay))]
        private readonly NotificationOverlay notifications = new NotificationOverlay
        {
            Anchor = Anchor.TopRight,
            Origin = Anchor.TopRight,
        };

        [Cached(typeof(IDialogOverlay))]
        private readonly DialogOverlay dialogs = new DialogOverlay();

        private static readonly List<string> created_paths = new List<string>();

        private string installationPath = null!;
        private ManagePane leftPane = null!;

        public TestSceneManageScreen()
        {
            Children = new Drawable[] { notifications, dialogs };
        }

        [SetUp]
        public void SetUp()
        {
            installationPath = createStableInstallation();
            created_paths.Add(installationPath);
        }

        [OneTimeTearDown]
        public void RemoveCreatedInstallations()
        {
            foreach (string path in created_paths)
            {
                try
                {
                    Directory.Delete(path, true);
                }
                catch (Exception)
                {
                    // a leftover temporary directory is not worth failing a test over.
                }
            }

            created_paths.Clear();
        }

        [Test]
        public void TestEmptyState()
        {
            AddStep("push screen", () => Stack.Push(new ManageScreen()));
            AddUntilStep("screen current", () => Stack.CurrentScreen is ManageScreen);
            AddUntilStep("two panes", () => this.ChildrenOfType<ManagePane>().Count(), () => Is.EqualTo(2));
        }

        [Test]
        public void TestSyncPreview()
        {
            AddStep("push screen", () => Stack.Push(new ManageScreen()));
            AddUntilStep("two panes", () => this.ChildrenOfType<ManagePane>().Count() == 2);
            AddStep("open installations", () =>
            {
                string otherPath = createStableInstallation();
                created_paths.Add(otherPath);
                File.WriteAllText(Path.Combine(otherPath, @"Skins", @"Test Skin", @"skin.ini"), "[General]\nName: Another Skin\nAuthor: Tester\n");

                ManagePane[] panes = this.ChildrenOfType<ManagePane>().ToArray();
                panes[0].Header.Instance.Value = ManageInstance.Create(ManageInstanceKind.Stable, installationPath, out _);
                panes[1].Header.Instance.Value = ManageInstance.Create(ManageInstanceKind.Stable, otherPath, out _);
            });
            AddStep("select skins", () => selectTab(ManageContentType.Skins));
            AddUntilStep("both lists ready", () => this.ChildrenOfType<ManagePane>().All(pane => pane.IsReady));
            AddStep("open sync preview", () => this.ChildrenOfType<ManageCentreBar>().Single().ChildrenOfType<IconButton>()
                                                   .Single(button => button.TooltipText.Equals(ManageScreenStrings.SyncTooltip)).TriggerClick());
            AddUntilStep("sync preview visible", () => this.ChildrenOfType<ManageSyncOverlay>().Single().Alpha > 0.99f);
            AddStep("deselect both columns", () =>
            {
                foreach (IconButton button in this.ChildrenOfType<ManageSyncOverlay>().Single().ChildrenOfType<IconButton>())
                    button.TriggerClick();
            });
            AddAssert("apply disabled without a selection", () => !this.ChildrenOfType<ManageSyncOverlay>().Single().ChildrenOfType<RoundedButton>().Last().Enabled.Value);
            AddStep("restore selection", () =>
            {
                foreach (IconButton button in this.ChildrenOfType<ManageSyncOverlay>().Single().ChildrenOfType<IconButton>())
                    button.TriggerClick();
            });
        }

        private void selectTab(ManageContentType category)
            => this.ChildrenOfType<TabItem<ManageContentType>>().Single(tab => tab.Value == category).TriggerClick();

        [Test]
        public void TestPaginationPreservesSelection()
        {
            AddStep("create a second page of skins", () =>
            {
                for (int i = 0; i < 200; ++i)
                    Directory.CreateDirectory(Path.Combine(installationPath, @"Skins", $@"Paged Skin {i:D3}"));
            });
            AddStep("push screen", () => Stack.Push(new ManageScreen()));
            AddUntilStep("two panes", () => this.ChildrenOfType<ManagePane>().Count() == 2);
            AddStep("open installation", () =>
            {
                leftPane = this.ChildrenOfType<ManagePane>().First();
                leftPane.Header.Instance.Value = ManageInstance.Create(ManageInstanceKind.Stable, installationPath, out _);
            });
            AddStep("select skins", () => selectTab(ManageContentType.Skins));
            AddUntilStep("first page loaded", () => leftPane.IsReady && leftPane.Rows.Count == 200);
            AddStep("select all matches", () => leftPane.ChildrenOfType<ManageContentList>().Single().ToggleSelectMatches());
            AddAssert("selection covers both pages", () => leftPane.SelectedKeys.Count(), () => Is.EqualTo(201));
            AddStep("go to second page", () => leftPane.ChildrenOfType<PageSelector>().Single().CurrentPage.Value = 1);
            AddUntilStep("last item is still selected", () => leftPane.Rows.Count == 1 && leftPane.Rows[0].IsSelected);
            AddStep("filter to the last item", () => leftPane.ChildrenOfType<ManageContentList>().Single().Search(@"Test Skin"));
            AddAssert("filter resets page and selection", () => leftPane.Rows.Count == 1 && !leftPane.SelectedKeys.Any());
        }

        [Test]
        public void TestDeleteSelectedWithoutTarget()
        {
            AddStep("push screen", () => Stack.Push(new ManageScreen()));
            AddUntilStep("two panes", () => this.ChildrenOfType<ManagePane>().Count() == 2);
            AddStep("open source only", () =>
            {
                leftPane = this.ChildrenOfType<ManagePane>().First();
                leftPane.Header.Instance.Value = ManageInstance.Create(ManageInstanceKind.Stable, installationPath, out _);
            });
            AddStep("select skins", () => selectTab(ManageContentType.Skins));
            AddUntilStep("skin loaded", () => leftPane.IsReady && leftPane.Rows.Count == 1);
            AddStep("tick skin", () => leftPane.Rows.Single().Selected.Value = true);
            AddStep("delete selection", () => this.ChildrenOfType<ManageCentreBar>().Single().ChildrenOfType<IconButton>()
                                                  .Single(button => button.TooltipText.Equals(ManageScreenStrings.DeleteSelected(1))).TriggerClick());
            AddUntilStep("confirmation opened", () => dialogs.ChildrenOfType<PopupDialogOkButton>().Any());
            AddAssert("skin still exists", () => Directory.Exists(Path.Combine(installationPath, @"Skins", @"Test Skin")));
            AddStep("confirm deletion", () => dialogs.ChildrenOfType<PopupDialogOkButton>().Single().TriggerClick());
            AddUntilStep("skin removed and list refreshed", () => leftPane.IsReady && leftPane.Rows.Count == 0
                                                                   && !Directory.Exists(Path.Combine(installationPath, @"Skins", @"Test Skin")));
        }

        [Test]
        public void TestStableInstallation()
        {
            AddStep("push screen", () => Stack.Push(new ManageScreen()));
            AddUntilStep("two panes", () => this.ChildrenOfType<ManagePane>().Count(), () => Is.EqualTo(2));

            AddStep("select left pane", () =>
            {
                leftPane = this.ChildrenOfType<ManagePane>().First();

                ManageInstance? instance = ManageInstance.Create(ManageInstanceKind.Stable, installationPath, out ManageInstanceValidationError error);
                Assert.IsNotNull(instance, $@"{error} at {installationPath}");

                leftPane.Header.Instance.Value = instance;
            });

            AddAssert("instance selected", () => leftPane.Instance != null);
            AddUntilStep("statistics shown", () => this.ChildrenOfType<ManageStatisticsView>().Any());

            AddStep("show beatmaps", () => leftPane.SetContent(ManageContentType.Beatmaps));
            AddUntilStep("rows loaded", () => leftPane.Rows.Count, () => Is.EqualTo(1));
            AddUntilStep("beatmaps listed", () => this.ChildrenOfType<ManageBeatmapSetRow>().Count(), () => Is.EqualTo(1));

            AddStep("expand first set", () => this.ChildrenOfType<ManageBeatmapSetRow>().First().Expanded.Value = true);
            AddUntilStep("difficulties listed", () => this.ChildrenOfType<ManageBeatmapSetRow>().First().Expanded.Value);

            AddStep("show skins", () => leftPane.SetContent(ManageContentType.Skins));
            AddUntilStep("skins listed", () => this.ChildrenOfType<ManageSkinRow>().Count(), () => Is.EqualTo(1));

            AddStep("search for nothing", () => this.ChildrenOfType<ManageContentList>().First().Search("no such skin"));
            AddUntilStep("no rows", () => this.ChildrenOfType<ManageSkinRow>().Count(), () => Is.EqualTo(0));

            AddStep("clear search", () => this.ChildrenOfType<ManageContentList>().First().Search(string.Empty));
            AddUntilStep("row back", () => this.ChildrenOfType<ManageSkinRow>().Count(), () => Is.EqualTo(1));
        }

        [Test]
        public void TestTabBarSwitchesBothPanes()
        {
            AddStep("push screen", () => Stack.Push(new ManageScreen()));
            AddUntilStep("two panes", () => this.ChildrenOfType<ManagePane>().Count(), () => Is.EqualTo(2));

            AddStep("click skins tab", () => this.ChildrenOfType<TabItem<ManageContentType>>().First(t => t.Value == ManageContentType.Skins).TriggerClick());

            AddUntilStep("both panes show skins", () => this.ChildrenOfType<ManagePane>().All(p => p.Content == ManageContentType.Skins));
        }

        [Test]
        public void TestTextIsNotTruncated()
        {
            AddStep("push screen", () => Stack.Push(new ManageScreen()));
            AddUntilStep("two panes", () => this.ChildrenOfType<ManagePane>().Count(), () => Is.EqualTo(2));

            AddStep("select left pane", () =>
            {
                leftPane = this.ChildrenOfType<ManagePane>().First();

                ManageInstance? instance = ManageInstance.Create(ManageInstanceKind.Stable, installationPath, out ManageInstanceValidationError error);
                Assert.IsNotNull(instance, $@"{error} at {installationPath}");

                leftPane.Header.Instance.Value = instance;
            });

            // the address is a relative-width, truncating text: if it was given no room it would read as "...".
            AddUntilStep("address shows the installation", () => this.ChildrenOfType<ManagePaneHeader>().First().ChildrenOfType<ManageRowText>()
                                                                     .Any(t => t.Text.ToString() == $@"[{ManagePaneHeader.GetKindLabel(ManageInstanceKind.Stable)}] {installationPath}"));

            // a truncating text which was handed no width at all collapses to "...", which is what the address used to do.
            AddAssert("address has room to show the path", () => this.ChildrenOfType<ManagePaneHeader>().First().ChildrenOfType<ManageRowText>()
                                                                     .Single(t => t.Text.ToString().StartsWith('[')).DrawWidth, () => Is.GreaterThan(200));

            // the values of the statistics sit in auto-sized columns, where a relative width would collapse to "..." too.
            AddUntilStep("statistics shown", () => this.ChildrenOfType<ManageStatisticsView>().Any());
            AddUntilStep("statistics values present", () => this.ChildrenOfType<ManageStatisticsView>().Single().ChildrenOfType<ManageRowText>().Count(), () => Is.GreaterThan(5));
            AddUntilStep("statistics not truncated", () => this.ChildrenOfType<ManageStatisticsView>().Single().ChildrenOfType<ManageRowText>().All(t => !t.IsTruncated));
        }

        [Test]
        public void TestAddressAreaOpensPicker()
        {
            AddStep("push screen", () => Stack.Push(new ManageScreen()));
            AddUntilStep("two panes", () => this.ChildrenOfType<ManagePane>().Count(), () => Is.EqualTo(2));

            AddStep("click address area", () => this.ChildrenOfType<ManagePaneHeader>().First().ChildrenOfType<OsuClickableContainer>().First().TriggerClick());

            AddUntilStep("picker shown", () => this.ChildrenOfType<ManageInstancePopover>().Count(), () => Is.EqualTo(1));
            AddAssert("picker has a directory selector", () => this.ChildrenOfType<ManageInstancePopover>().Single().ChildrenOfType<OsuDirectorySelector>().Any());

            AddStep("hide picker", () => this.ChildrenOfType<ManageInstancePopover>().First().HidePopover());
            AddUntilStep("picker gone", () => this.ChildrenOfType<ManageInstancePopover>().Count(), () => Is.EqualTo(0));
        }

        [Test]
        public void TestEmptyStateOffersRunningInstallation()
        {
            AddStep("push screen", () => Stack.Push(new ManageScreen()));
            AddUntilStep("two panes", () => this.ChildrenOfType<ManagePane>().Count(), () => Is.EqualTo(2));

            AddUntilStep("both panes offer the running installation", () => this.ChildrenOfType<RoundedButton>()
                                                                                .Count(b => b.Text.ToString() == ManageScreenStrings.OpenCurrentInstance.ToString()),
                () => Is.EqualTo(2));

            AddStep("open running installation", () => this.ChildrenOfType<RoundedButton>()
                                                           .First(b => b.Text.ToString() == ManageScreenStrings.OpenCurrentInstance.ToString())
                                                           .TriggerClick());

            // the database of the running client is already open, so this is the case a second connection is rejected for.
            AddUntilStep("running installation shown", () => this.ChildrenOfType<ManagePane>().Count(p => p.Instance?.IsRunning == true), () => Is.EqualTo(1));
            AddUntilStep("statistics shown", () => this.ChildrenOfType<ManageStatisticsView>().Any());

            // reading the statistics has to reach the database, which can only happen through the access which owns it.
            AddUntilStep("database was read", () => this.ChildrenOfType<ManageRowText>().Any(t => t.Text.ToString() == RealmAccess.SCHEMA_VERSION.ToString()), () => Is.True);
        }

        [Test]
        public void TestSameInstallationCannotBeOpenedTwice()
        {
            AddStep("push screen", () => Stack.Push(new ManageScreen()));
            AddUntilStep("two panes", () => this.ChildrenOfType<ManagePane>().Count(), () => Is.EqualTo(2));

            AddStep("show the installation on the left", () =>
            {
                ManageInstance? instance = ManageInstance.Create(ManageInstanceKind.Stable, installationPath, out ManageInstanceValidationError error);
                Assert.IsNotNull(instance, $@"{error} at {installationPath}");

                this.ChildrenOfType<ManagePane>().First().Header.Instance.Value = instance;
            });

            AddUntilStep("left pane shows it", () => this.ChildrenOfType<ManagePane>().First().Instance != null);

            AddStep("show it on the right too", () =>
            {
                ManageInstance? instance = ManageInstance.Create(ManageInstanceKind.Stable, installationPath, out _);
                Assert.IsNotNull(instance);

                this.ChildrenOfType<ManagePane>().Last().Header.Instance.Value = instance;
            });

            AddUntilStep("rejection reported", () => this.ChildrenOfType<ManageRowText>()
                                                         .Any(t => t.Text.ToString() == ManageScreenStrings.InstanceAlreadyOpen.ToString()),
                () => Is.True);

            AddAssert("right pane stayed empty", () => this.ChildrenOfType<ManagePane>().Last().Instance, () => Is.Null);
            AddAssert("left pane kept it", () => this.ChildrenOfType<ManagePane>().First().Instance, () => Is.Not.Null);
        }

        /// <summary>
        /// Creates a directory which looks enough like an osu!stable installation for the manage screen to read it.
        /// </summary>
        private static string createStableInstallation()
        {
            string root = Path.Combine(Path.GetTempPath(), $@"g0v0-manage-{Guid.NewGuid():N}");

            Directory.CreateDirectory(Path.Combine(root, @"Songs", @"12345"));
            Directory.CreateDirectory(Path.Combine(root, @"Skins", @"Test Skin"));

            writeBeatmap(Path.Combine(root, @"Songs", @"12345", @"Test Artist - Test Song (Tester) [Easy].osu"), @"Easy", 67890, 3);
            writeBeatmap(Path.Combine(root, @"Songs", @"12345", @"Test Artist - Test Song (Tester) [Hard].osu"), @"Hard", 67891, 3);

            File.WriteAllText(Path.Combine(root, @"Skins", @"Test Skin", @"skin.ini"),
                "[General]" + Environment.NewLine
                            + "Name: Test Skin" + Environment.NewLine
                            + "Author: Tester" + Environment.NewLine);

            return root;
        }

        private static void writeBeatmap(string path, string difficultyName, int beatmapId, int mode)
        {
            File.WriteAllLines(path, new[]
            {
                @"osu file format v14",
                string.Empty,
                @"[General]",
                $@"Mode: {mode}",
                string.Empty,
                @"[Metadata]",
                @"Title:Test Song",
                @"Artist:Test Artist",
                @"Creator:Tester",
                $@"Version:{difficultyName}",
                @"BeatmapSetID:12345",
                $@"BeatmapID:{beatmapId}",
                string.Empty,
                @"[HitObjects]",
            });
        }
    }
}
