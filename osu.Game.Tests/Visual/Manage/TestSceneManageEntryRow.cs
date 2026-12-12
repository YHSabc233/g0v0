// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Testing;
using osu.Game.Overlays;
using osu.Game.Screens.Manage;
using osuTK;

namespace osu.Game.Tests.Visual.Manage
{
    [TestFixture]
    public partial class TestSceneManageEntryRow : OsuTestScene
    {
        [Cached]
        private readonly OverlayColourProvider colours = new OverlayColourProvider(OverlayColourScheme.Blue);

        private const float list_width = 420;

        private ManageBeatmapSetRow row = null!;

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

            MarqueeContainer marquee() => row.ChildrenOfType<MarqueeContainer>().Single();
            ManageRowText title() => marquee().ChildrenOfType<ManageRowText>().First();

            AddUntilStep("row loaded", () => row.IsLoaded);
            AddAssert("title does not fit", () => title().DrawWidth, () => Is.GreaterThan(marquee().DrawWidth * 2));

            // a marquee neither clips nor scrolls its content on its own: without a masked cell, the rest of the title is
            // drawn over the artist column until the scroll starts.
            AddAssert("title is clipped to its cell", () => marquee().Parent is CompositeDrawable { Masking: true });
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
