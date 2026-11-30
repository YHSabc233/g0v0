// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Linq;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Testing;
using osu.Game.Configuration;
using osu.Game.Graphics.Containers;
using osu.Game.Overlays;
using osu.Game.Overlays.Notifications;
using osuTK;
using osuTK.Input;

namespace osu.Game.Tests.Visual.UserInterface
{
    [TestFixture]
    public partial class TestSceneLegacyNotificationToasts : OsuManualInputManagerTestScene
    {
        [Resolved]
        private OsuConfigManager config { get; set; } = null!;

        private NotificationOverlay overlay = null!;
        private LegacyNotificationToasts toasts = null!;

        [SetUpSteps]
        public void SetUpSteps()
        {
            AddStep("enable legacy notifications", () => config.SetValue(OsuSetting.LegacyNotifications, true));
            AddStep("create overlay", () =>
            {
                InputManager.MoveMouseTo(Vector2.Zero);

                toasts = new LegacyNotificationToasts();
                Child = new DependencyProvidingContainer
                {
                    RelativeSizeAxes = Axes.Both,
                    CachedDependencies = new (System.Type, object)[] { (typeof(LegacyNotificationToasts), toasts) },
                    Children = new Drawable[]
                    {
                        overlay = new NotificationOverlay
                        {
                            Anchor = Anchor.TopRight,
                            Origin = Anchor.TopRight,
                        },
                        toasts,
                    },
                };
            });
        }

        [TearDownSteps]
        public void TearDownSteps() => AddStep("disable legacy notifications", () => config.SetValue(OsuSetting.LegacyNotifications, false));

        private Drawable[] shownToasts() => toasts.ChildrenOfType<OsuTextFlowContainer>().Select(t => t.Parent!).ToArray();

        [Test]
        public void TestToastsStackFromBottomRight()
        {
            AddStep("post info", () => overlay.Post(new SimpleNotification { Text = "Beatmap import complete. You can find your new beatmap in song select." }));
            AddStep("post error", () => overlay.Post(new SimpleErrorNotification { Text = "Your score could not be submitted." }));
            AddUntilStep("two toasts shown", () => shownToasts().Length == 2 && shownToasts().All(t => t.Alpha > 0.9f));
            AddAssert("toast tray not used", () => overlay.ToastCount == 0);
            AddAssert("kept in the panel", () => overlay.UnreadCount.Value == 2);
            AddUntilStep("newest at the bottom right", () =>
            {
                var shown = shownToasts();
                var older = shown[0].ScreenSpaceDrawQuad;
                var newer = shown[1].ScreenSpaceDrawQuad;
                var window = toasts.ScreenSpaceDrawQuad;
                return newer.TopLeft.Y >= older.BottomLeft.Y - 1 && window.BottomRight.X - newer.BottomRight.X < 1 && newer.BottomRight.Y < window.BottomRight.Y;
            });
        }

        [Test]
        public void TestClickRunsAction()
        {
            bool activated = false;

            AddStep("post notification with action", () => overlay.Post(new SimpleNotification
            {
                Text = "Click to open your downloads.",
                Activated = () => activated = true,
            }));
            AddUntilStep("toast shown", () => shownToasts().Any(t => t.Alpha > 0.9f));
            AddStep("click toast", () =>
            {
                InputManager.MoveMouseTo(shownToasts().Single());
                InputManager.Click(MouseButton.Left);
            });
            AddAssert("action run", () => activated);
            AddUntilStep("toast gone", () => shownToasts().Length == 0);
        }

        [Test]
        public void TestTransientNotificationNotKept()
        {
            AddStep("post transient", () => overlay.Post(new SimpleNotification { Text = "Hi", Transient = true }));
            AddUntilStep("toast shown", () => shownToasts().Length == 1);
            AddAssert("not in the panel", () => overlay.UnreadCount.Value == 0);
            AddUntilStep("toast fades after its time", () => shownToasts().Length == 0);
        }

        [Test]
        public void TestDisabledUsesToastTray()
        {
            AddStep("disable legacy notifications", () => config.SetValue(OsuSetting.LegacyNotifications, false));
            AddStep("post info", () => overlay.Post(new SimpleNotification { Text = "Hello" }));
            AddUntilStep("in the toast tray", () => overlay.ToastCount == 1);
            AddAssert("no legacy toast", () => shownToasts().Length == 0);
        }
    }
}
