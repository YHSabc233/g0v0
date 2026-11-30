// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Linq;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Testing;
using osu.Game.Configuration;
using osu.Game.Screens.Menu;
using osuTK.Input;

namespace osu.Game.Tests.Visual.Menus
{
    [TestFixture]
    public partial class TestSceneLegacyMainMenu : OsuGameTestScene
    {
        [Test]
        public void TestLegacyMainMenuToggleAndInteraction()
        {
            AddStep("enable legacy main menu", () => Game.LocalConfig.SetValue(OsuSetting.LegacyMainMenu, true));

            AddUntilStep("wait for legacy buttons visible", () =>
            {
                var legacyButtons = Game.ChildrenOfType<LegacyButtonSystem>().FirstOrDefault();
                return legacyButtons != null && legacyButtons.IsPresent;
            });

            AddUntilStep("modern button system hidden", () =>
            {
                var modernButtons = Game.ChildrenOfType<ButtonSystem>().FirstOrDefault();
                return modernButtons == null || !modernButtons.IsPresent;
            });

            AddAssert("legacy music control present", () => Game.ChildrenOfType<LegacyMusicControl>().Any(m => m.IsPresent));
            AddAssert("legacy side flashes present", () => Game.ChildrenOfType<LegacyMenuSideFlashes>().Any(f => f.IsPresent));

            AddStep("open buttons with P", () => InputManager.Key(Key.P));
            AddUntilStep("legacy buttons open", () =>
            {
                var legacyButtons = Game.ChildrenOfType<LegacyButtonSystem>().FirstOrDefault();
                return legacyButtons != null && !legacyButtons.IsIdle;
            });

            AddWaitStep("settle main menu animation", 3);
            AddStep("move cursor over menu", () => InputManager.MoveMouseTo(Game.ChildrenOfType<LegacyMenuButton>().First(b => b.Kind == "options")));

            AddStep("hover direct button", () => InputManager.MoveMouseTo(Game.ChildrenOfType<LegacyButtonSystem.DirectButton>().Single()));
            AddUntilStep("direct over sprite faded in", () =>
            {
                var direct = Game.ChildrenOfType<LegacyButtonSystem.DirectButton>().Single();

                // the button is drawn from art; a resources package without it leaves nothing to hover or fade.
                if (direct.DrawSize.X <= 0)
                    return true;

                return direct.ChildrenOfType<osu.Framework.Graphics.Sprites.Sprite>().Last().Alpha > 0.99f;
            });

            AddStep("move cursor away from direct", () => InputManager.MoveMouseTo(Game.ChildrenOfType<LegacyMenuButton>().First(b => b.Kind == "options")));
            AddUntilStep("direct over sprite faded out", () =>
            {
                var direct = Game.ChildrenOfType<LegacyButtonSystem.DirectButton>().Single();
                return direct.ChildrenOfType<osu.Framework.Graphics.Sprites.Sprite>().Last().Alpha < 0.01f;
            });

            AddStep("switch to play tier with P", () => InputManager.Key(Key.P));
            AddUntilStep("on play tier", () =>
            {
                var legacyButtons = Game.ChildrenOfType<LegacyButtonSystem>().FirstOrDefault();
                return legacyButtons != null && legacyButtons.CurrentTier == LegacyButtonSystem.MenuTier.Play;
            });

            AddWaitStep("settle play menu animation", 3);

            AddStep("press escape to return to main tier", () => InputManager.Key(Key.Escape));
            AddUntilStep("on main tier", () =>
            {
                var legacyButtons = Game.ChildrenOfType<LegacyButtonSystem>().FirstOrDefault();
                return legacyButtons != null && legacyButtons.CurrentTier == LegacyButtonSystem.MenuTier.Main;
            });

            AddStep("press escape to return to idle", () => InputManager.Key(Key.Escape));
            AddUntilStep("buttons idle", () =>
            {
                var legacyButtons = Game.ChildrenOfType<LegacyButtonSystem>().FirstOrDefault();
                return legacyButtons != null && legacyButtons.IsIdle;
            });

            AddStep("disable legacy main menu", () => Game.LocalConfig.SetValue(OsuSetting.LegacyMainMenu, false));
            AddUntilStep("modern buttons restored", () =>
            {
                var modernButtons = Game.ChildrenOfType<ButtonSystem>().FirstOrDefault();
                return modernButtons != null && modernButtons.IsPresent;
            });
        }

        /// <summary>
        /// Both tiers opened, for a look at the cookie and the buttons.
        /// </summary>
        [Test]
        public void TestTiersOpened()
        {
            AddStep("enable legacy main menu", () => Game.LocalConfig.SetValue(OsuSetting.LegacyMainMenu, true));
            AddUntilStep("legacy buttons visible", () => Game.ChildrenOfType<LegacyButtonSystem>().FirstOrDefault()?.IsPresent == true);
            AddWaitStep("let the menu settle", 5);

            // the menu opens on the main tier (P would go on to the play tier).
            AddUntilStep("main tier open", () => Game.ChildrenOfType<LegacyButtonSystem>().First() is { IsIdle: false, CurrentTier: LegacyButtonSystem.MenuTier.Main });
            AddStep("move cursor aside", () => InputManager.MoveMouseTo(Game.ScreenSpaceDrawQuad.BottomLeft + new osuTK.Vector2(40, -200)));
            AddWaitStep("settle", 3);
            // the menu goes idle after six seconds without input.
            AddStep("nudge the cursor", () => InputManager.MoveMouseTo(Game.ScreenSpaceDrawQuad.BottomLeft + new osuTK.Vector2(41, -200)));
            AddUntilStep("buttons in", () => Game.ChildrenOfType<LegacyMenuButton>().Any(b => b.IsPresent && b.Alpha > 0.99f));
            AddWaitStep("slide in", 2);
            AddStep("main tier shown", () => { });

            AddStep("switch to play tier with P", () => InputManager.Key(Key.P));
            AddUntilStep("play tier open", () => Game.ChildrenOfType<LegacyButtonSystem>().First().CurrentTier == LegacyButtonSystem.MenuTier.Play);
            AddWaitStep("settle", 3);
            // the menu goes idle after six seconds without input.
            AddStep("nudge the cursor", () => InputManager.MoveMouseTo(Game.ScreenSpaceDrawQuad.BottomLeft + new osuTK.Vector2(41, -200)));
            AddUntilStep("buttons in", () => Game.ChildrenOfType<LegacyMenuButton>().Any(b => b.IsPresent && b.Alpha > 0.99f));
            AddWaitStep("slide in", 2);
            AddStep("play tier shown", () => { });

            AddStep("disable legacy main menu", () => Game.LocalConfig.SetValue(OsuSetting.LegacyMainMenu, false));
        }
    }
}
