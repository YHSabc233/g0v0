// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Testing;
using osu.Game.Graphics.UserInterfaceV2;
using osu.Game.Overlays;
using osu.Game.Screens.Manage;
using osuTK;
using osuTK.Input;

namespace osu.Game.Tests.Visual.Manage
{
    [TestFixture]
    public partial class TestSceneManageEntryRow : OsuManualInputManagerTestScene
    {
        [Cached]
        private readonly OverlayColourProvider colours = new OverlayColourProvider(OverlayColourScheme.Blue);

        private const float list_width = 420;

        private ManageBeatmapSetRow row = null!;

        [Test]
        public void TestNonExpandableRows()
        {
            ManageEntryRow[] rows = null!;

            AddStep("show non-expandable rows", () =>
            {
                var actions = new TestActions();
                rows = Enumerable.Range(1, 2).SelectMany(i => new ManageEntryRow[]
                {
                    new ManageSkinRow(new ManageSkinEntry { Name = $"Skin {i}", Creator = "Tester" }, actions),
                    new ManageSettingRow(new ManageSettingEntry { Name = $"Setting {i}", Value = "true", Type = ManageSettingType.Boolean }, actions),
                    new ManageScoreRow(new ManageScoreEntry { BeatmapName = $"Replay {i}", Player = "Tester" }, actions),
                    new ManageRulesetRow(new ManageRulesetEntry { Name = $"Ruleset {i}", CanToggle = true }, actions),
                }).ToArray();

                Child = new FillFlowContainer
                {
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    Width = 760,
                    AutoSizeAxes = Axes.Y,
                    Direction = FillDirection.Vertical,
                    Spacing = new Vector2(0, 1),
                    Children = rows,
                };
            });

            AddUntilStep("rows loaded", () => rows.All(r => r.IsLoaded));
            AddUntilStep("rows have their full height", () => rows.All(r => r.DrawHeight >= ManageEntryRow.ROW_HEIGHT - 0.01f));
            AddAssert("replay rows hold two lines", () => rows.OfType<ManageScoreRow>().All(r => r.DrawHeight > ManageEntryRow.ROW_HEIGHT + 10));
            AddAssert("rows do not overlap", () => rows.Zip(rows.Skip(1)).All(pair =>
                pair.First.ScreenSpaceDrawQuad.BottomLeft.Y <= pair.Second.ScreenSpaceDrawQuad.TopLeft.Y));
        }

        [Test]
        public void TestBuiltInSkinKeepsDisabledActions()
        {
            ManageSkinRow builtIn = null!;
            ManageSkinRow installed = null!;

            AddStep("create rows", () => Child = new FillFlowContainer
            {
                Anchor = Anchor.Centre,
                Origin = Anchor.Centre,
                Width = 620,
                AutoSizeAxes = Axes.Y,
                Direction = FillDirection.Vertical,
                Children = new Drawable[]
                {
                    builtIn = new ManageSkinRow(new ManageSkinEntry { Key = "built-in", Name = "Built-in", BuiltIn = true }, new TestActions()),
                    installed = new ManageSkinRow(new ManageSkinEntry { Key = "installed", Name = "Installed", Creator = "Tester" }, new TestActions()),
                },
            });

            AddUntilStep("rows loaded", () => builtIn.IsLoaded && installed.IsLoaded);

            // a skin which cannot be changed keeps its buttons, disabled, so that the row is laid out like every other one.
            AddAssert("both rows offer both actions", () => builtIn.ChildrenOfType<ManageRowButton>().Count() == 2 && installed.ChildrenOfType<ManageRowButton>().Count() == 2);
            AddAssert("actions of the built-in skin are disabled", () => builtIn.ChildrenOfType<ManageRowButton>().All(b => !b.Enabled.Value));
            AddAssert("actions of the installed skin are enabled", () => installed.ChildrenOfType<ManageRowButton>().All(b => b.Enabled.Value));
            AddAssert("names share the same width", () => builtIn.ChildrenOfType<ManageRowText>().First().DrawWidth,
                () => Is.EqualTo(installed.ChildrenOfType<ManageRowText>().First().DrawWidth).Within(0.5f));
        }

        [Test]
        public void TestRowCheckbox()
        {
            CompactCheckbox checkbox() => row.ChildrenOfType<CompactCheckbox>().Single();

            AddStep("create row", () => Child = row = createRow("12345", "Test Song"));
            AddUntilStep("unchecked checkbox visible", () => row.ChildrenOfType<CompactCheckbox>().SingleOrDefault() is { IsLoaded: true, IsPresent: true } && !row.IsSelected);
            AddStep("move to checkbox", () => InputManager.MoveMouseTo(checkbox()));
            AddStep("check row", () => InputManager.Click(MouseButton.Left));
            AddAssert("row selected without expanding", () => row.IsSelected && !row.Expanded.Value);
            AddStep("uncheck row", () => InputManager.Click(MouseButton.Left));
            AddAssert("row unselected", () => !row.IsSelected);
            AddStep("select through the row bindable", () => row.Selected.Value = true);
            AddAssert("checkbox checked", () => checkbox().Current.Value);
            AddStep("disable checkbox", () => row.Selected.Disabled = true);
            AddStep("click disabled checkbox", () => InputManager.Click(MouseButton.Left));
            AddAssert("row still selected", () => row.IsSelected);
        }

        [Test]
        public void TestLongTitleScrollsWithinItsCell()
        {
            AddStep("create row", () => Child = new Container
            {
                Anchor = Anchor.Centre,
                Origin = Anchor.Centre,
                Size = new Vector2(list_width, 120),
                Child = row = createRow("12345", new string('W', 120)),
            });

            // the row scrolls both the title and the artist, so the title is singled out by its content.
            MarqueeContainer marquee() => row.ChildrenOfType<MarqueeContainer>()
                                             .Single(m => m.ChildrenOfType<ManageRowText>().Any(t => t.Text.ToString().StartsWith('W')));

            ManageRowText title() => marquee().ChildrenOfType<ManageRowText>().First();

            AddUntilStep("row loaded", () => row.IsLoaded);
            AddAssert("title does not fit", () => title().DrawWidth, () => Is.GreaterThan(marquee().DrawWidth * 2));

            // a marquee neither clips nor scrolls its content on its own: without a masked cell, the rest of the title is
            // drawn over the artist column until the scroll starts.
            AddAssert("title is clipped to its cell", () => marquee().Parent is { Masking: true });
            AddUntilStep("title scrolls", () => title().ScreenSpaceDrawQuad.TopLeft.X < marquee().ScreenSpaceDrawQuad.TopLeft.X - 20);
        }

        [Test]
        public void TestSetWithoutIdentifierShowsPlaceholder()
        {
            AddStep("create row", () => Child = row = createRow(string.Empty, "Test Song"));

            AddUntilStep("row loaded", () => row.IsLoaded);
            AddAssert("identifier shown", () => row.ChildrenOfType<ManageRowText>().Any(t => t.Text.ToString() == "—"));
        }

        [Test]
        public void TestSetWithIdentifierShowsIt()
        {
            AddStep("create row", () => Child = row = createRow("12345", "Test Song"));

            AddUntilStep("row loaded", () => row.IsLoaded);
            AddAssert("identifier shown", () => row.ChildrenOfType<ManageRowText>().Any(t => t.Text.ToString() == "12345"));
            AddAssert("no placeholder", () => row.ChildrenOfType<ManageRowText>().All(t => t.Text.ToString() != "—"));
        }

        private static ManageBeatmapSetRow createRow(string displayId, string title) => new ManageBeatmapSetRow(
            new ManageBeatmapSetEntry
            {
                Key = "12345",
                DisplayID = displayId,
                OnlineID = displayId.Length > 0 ? 12345 : -1,
                Title = title,
                Artist = "Test Artist",
                Difficulties =
                {
                    new ManageDifficultyEntry
                    {
                        Key = "67890",
                        OnlineID = 67890,
                        DifficultyName = "Easy",
                        RulesetShortName = "osu",
                        Mapper = "Tester",
                    },
                },
            },
            new TestActions(),
            false);

        private class TestActions : IManageEntryActions
        {
            public Task DeleteAsync(ManageContentType content, string key, string displayName) => Task.CompletedTask;

            public Task ExportAsync(ManageContentType content, string key) => Task.CompletedTask;

            public Task SetDifficultyHiddenAsync(ManageBeatmapSetEntry set, ManageDifficultyEntry difficulty, bool hidden) => Task.CompletedTask;

            public Task SetRulesetEnabledAsync(ManageRulesetEntry ruleset, bool enabled) => Task.CompletedTask;

            public Task EditSettingAsync(ManageSettingEntry setting) => Task.CompletedTask;

            public Task RemoveFromCollectionAsync(ManageCollectionEntry collection, string hash) => Task.CompletedTask;
        }
    }
}
