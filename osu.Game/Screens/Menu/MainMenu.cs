// Copyright (c) ppy Pty Ltd <contact@ppy.sh> & GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE & LICENCE-OSU file in the repository root for full licence text.

#nullable disable

using System;
using System.Diagnostics;
using System.Linq;
using JetBrains.Annotations;
using osu.Framework.Allocation;
using osu.Framework.Audio;
using osu.Framework.Audio.Sample;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Input.Bindings;
using osu.Framework.Input.Events;
using osu.Framework.Localisation;
using osu.Framework.Logging;
using osu.Framework.Platform;
using osu.Framework.Screens;
using osu.Framework.Threading;
using osu.Game.Audio;
using osu.Game.Beatmaps;
using osu.Game.Configuration;
using osu.Game.Graphics;
using osu.Game.Graphics.Containers;
using osu.Game.Input.Bindings;
using osu.Game.IO;
using osu.Game.Localisation;
using osu.Game.Online.API;
using osu.Game.Online.Matchmaking;
using osu.Game.Overlays;
using osu.Game.Overlays.Dialog;
using osu.Game.Overlays.SkinEditor;
using osu.Game.Overlays.Volume;
using osu.Game.Rulesets;
using osu.Game.Screens.Backgrounds;
using osu.Game.Screens.Edit;
using osu.Game.Screens.Manage;
using osu.Game.Screens.OnlinePlay.DailyChallenge;
using osu.Game.Screens.OnlinePlay.Matchmaking.Intro;
using osu.Game.Screens.OnlinePlay.Multiplayer;
using osu.Game.Screens.OnlinePlay.Playlists;
using osu.Game.Screens.Select;
using osu.Game.Seasonal;
using osu.Game.Skinning;
using osuTK;
using osuTK.Graphics;

namespace osu.Game.Screens.Menu
{
    public partial class MainMenu : OsuScreen, IHandlePresentBeatmap, IKeyBindingHandler<GlobalAction>, ISamplePlaybackDisabler
    {
        public const float FADE_IN_DURATION = 300;

        public const float FADE_OUT_DURATION = 400;

        public override bool HideOverlaysOnEnter => legacyMenuEnabled?.Value == true ? legacyButtons?.IsIdle != false : (Buttons == null || Buttons.State == ButtonSystemState.Initial);

        public override bool AllowUserExit => false;

        public override bool AllowExternalScreenChange => true;

        public override bool? AllowGlobalTrackControl => true;

        private MenuSideFlashes sideFlashes;

        protected ButtonSystem Buttons;

        [Resolved]
        private GameHost host { get; set; }

        [Resolved]
        private INotificationOverlay notifications { get; set; }

        [Resolved]
        private MusicController musicController { get; set; }

        [Resolved]
        private IAPIProvider api { get; set; }

        [Resolved]
        private Storage storage { get; set; }

        [Resolved(canBeNull: true)]
        private LoginOverlay login { get; set; }

        [Resolved(canBeNull: true)]
        private IDialogOverlay dialogOverlay { get; set; }

        // used to stop kiai fountain samples when navigating to other screens
        IBindable<bool> ISamplePlaybackDisabler.SamplePlaybackDisabled => samplePlaybackDisabled;
        private readonly Bindable<bool> samplePlaybackDisabled = new Bindable<bool>();

        protected override BackgroundScreen CreateBackground() => new BackgroundScreenDefault { UseLegacyMainMenuBackground = true };

        protected override bool PlayExitSound => false;

        private Bindable<double> holdDelay;
        private Bindable<bool> loginDisplayed;
        private Bindable<bool> showMobileDisclaimer;
        private Bindable<bool> legacyMenuEnabled;
        private Bindable<bool> festiveTheming;
        private Bindable<MainMenuLightingStyle> mainMenuLightingStyle;
        private LegacyButtonSystem legacyButtons;
        private LegacyMusicControl legacyMusicControl;
        private LegacyMenuTip legacyMenuTip;
        private LegacyMenuSideFlashes legacySideFlashes;

        private HoldToExitGameOverlay holdToExitGameOverlay;

        private bool exitConfirmedViaDialog;
        private bool exitConfirmedViaHoldOrClick;

        private ParallaxContainer buttonsContainer;
        private SongTicker songTicker;
        private Container logoTarget;
        private OnlineMenuBanner onlineMenuBanner;
        private MenuTipDisplay menuTipDisplay;
        private FillFlowContainer bottomElementsFlow;
        private Drawable seasonalLighting;
        private Drawable kiaiFountains;

        private bool backgroundReady;

        [Resolved]
        private BackgroundEditorOverlay backgroundEditor { get; set; } = null!;

        private Sample reappearSampleSwoosh;

        [Resolved(canBeNull: true)]
        private SkinEditorOverlay skinEditor { get; set; }

        [Resolved]
        private OsuConfigManager config { get; set; } = null!;

        [CanBeNull]
        private IDisposable logoProxy;

        [CanBeNull]
        private OsuLogo ownedLogo;

        [BackgroundDependencyLoader(true)]
        private void load(BeatmapListingOverlay beatmapListing, SettingsOverlay settings, SessionStatics statics, AudioManager audio)
        {
            holdDelay = config.GetBindable<double>(OsuSetting.UIHoldActivationDelay);
            loginDisplayed = statics.GetBindable<bool>(Static.LoginOverlayDisplayed);
            showMobileDisclaimer = config.GetBindable<bool>(OsuSetting.ShowMobileDisclaimer);
            legacyMenuEnabled = config.GetBindable<bool>(OsuSetting.LegacyMainMenu);
            festiveTheming = config.GetBindable<bool>(OsuSetting.FestiveTheming);
            mainMenuLightingStyle = config.GetBindable<MainMenuLightingStyle>(OsuSetting.MainMenuLightingStyle);

            if (host.CanExit)
            {
                AddInternal(holdToExitGameOverlay = new HoldToExitGameOverlay
                {
                    Action = () =>
                    {
                        exitConfirmedViaHoldOrClick = holdDelay.Value > 0;
                        this.Exit();
                    }
                });
            }

            AddInternal(new BackgroundEditorHoldTrigger
            {
                BeginEdit = () => backgroundEditor.Show(),
            });

            AddRangeInternal(new[]
            {
                new ScrollAdjustsVolume(),
                buttonsContainer = new ParallaxContainer
                {
                    ParallaxAmount = 0.01f,
                    Children = new Drawable[]
                    {
                        Buttons = new ButtonSystem
                        {
                            OnEditBeatmap = () =>
                            {
                                Beatmap.SetDefault();
                                this.Push(new EditorLoader());
                            },
                            OnEditSkin = () =>
                            {
                                skinEditor?.Show();
                            },
                            OnManage = presentManageScreen,
                            OnSolo = loadSongSelect,
                            OnMultiplayer = () => this.Push(new Multiplayer()),
                            OnQuickPlay = loadQuickPlay,
                            OnRankedPlay = loadRankedPlay,
                            OnPlaylists = () => this.Push(new Playlists()),
                            OnDailyChallenge = room =>
                            {
                                if (statics.Get<bool>(Static.DailyChallengeIntroPlayed))
                                    this.Push(new DailyChallenge(room));
                                else
                                    this.Push(new DailyChallengeIntro(room));
                            },
                            OnExit = e =>
                            {
                                exitConfirmedViaHoldOrClick = e is MouseEvent;
                                this.Exit();
                            }
                        }
                    }
                },
                legacyButtons = new LegacyButtonSystem
                {
                    OnEditBeatmap = () =>
                    {
                        Beatmap.SetDefault();
                        this.Push(new EditorLoader());
                    },
                    OnEditSkin = () => skinEditor?.Show(),
                    OnSolo = loadSongSelect,
                    OnMultiplayer = () => this.Push(new Multiplayer()),
                    OnQuickPlay = loadQuickPlay,
                    OnRankedPlay = loadRankedPlay,
                    OnPlaylists = () => this.Push(new Playlists()),
                    OnDailyChallenge = room =>
                    {
                        if (statics.Get<bool>(Static.DailyChallengeIntroPlayed))
                            this.Push(new DailyChallenge(room));
                        else
                            this.Push(new DailyChallengeIntro(room));
                    },
                    OnExit = e =>
                    {
                        exitConfirmedViaHoldOrClick = e is MouseEvent;
                        this.Exit();
                    },
                    OnSettings = () => settings?.ToggleVisibility(),
                    OnBeatmapListing = () => beatmapListing?.ToggleVisibility(),
                    OnWake = triggerFirstInteractionOverlays,
                },
                new DrawSizePreservingFillContainer
                {
                    TargetDrawSize = new Vector2(640, 480),
                    Children = new Drawable[]
                    {
                        legacyMusicControl = new LegacyMusicControl(),
                        legacyMenuTip = new LegacyMenuTip(() => menuTipDisplay.GetNextTipText()),
                    },
                },
                legacySideFlashes = new LegacyMenuSideFlashes(),
                logoTarget = new Container { RelativeSizeAxes = Axes.Both, },
                songTicker = new SongTicker
                {
                    Anchor = Anchor.TopRight,
                    Origin = Anchor.TopRight,
                    Margin = new MarginPadding { Right = 15, Top = 5 },
                    Depth = -1,
                },
                bottomElementsFlow = new FillFlowContainer
                {
                    AutoSizeAxes = Axes.Both,
                    Direction = FillDirection.Vertical,
                    Anchor = Anchor.BottomCentre,
                    Origin = Anchor.BottomCentre,
                    Depth = -1,
                    Spacing = new Vector2(5),
                    Children = new Drawable[]
                    {
                        menuTipDisplay = new MenuTipDisplay
                        {
                            Anchor = Anchor.TopCentre,
                            Origin = Anchor.TopCentre,
                        },
                        onlineMenuBanner = new OnlineMenuBanner
                        {
                            // Keep the banner available until a server-provided content endpoint is ready.
                            FetchOnlineContent = false,
                            Anchor = Anchor.TopCentre,
                            Origin = Anchor.TopCentre,
                        }
                    }
                },
                holdToExitGameOverlay?.CreateProxy() ?? Empty()
            });

            Buttons.StateChanged += _ =>
            {
                if (!legacyMenuEnabled.Value && backgroundReady)
                    updateBackgroundState();
            };

            Buttons.OnSettings = () => settings?.ToggleVisibility();
            Buttons.OnBeatmapListing = () => beatmapListing?.ToggleVisibility();

            legacyButtons.StateChanged += _ =>
            {
                if (legacyMenuEnabled.Value && backgroundReady)
                    updateBackgroundState();
            };

            legacyMenuEnabled.BindValueChanged(onLegacyMenuChanged, true);

            reappearSampleSwoosh = audio.Samples.Get(@"Menu/reappear-swoosh");
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();
            GetContainingInputManager();

            applySeasonalUI();
            festiveTheming.BindValueChanged(_ => Scheduler.AddOnce(applySeasonalUI));
            mainMenuLightingStyle.BindValueChanged(_ => Scheduler.AddOnce(applySeasonalUI));
        }

        private bool useFestiveLighting => festiveTheming.Value && mainMenuLightingStyle.Value == MainMenuLightingStyle.Festive;

        private void applySeasonalUI()
        {
            // Necessary elements will be reinitialised, so begin by clearing the slate.
            foreach (var d in InternalChildren)
            {
                switch (d)
                {
                    case KiaiMenuFountains:
                    case MainMenuSeasonalLighting:
                    case MenuSideFlashes:
                        d.FadeOut(500).Expire();
                        break;
                }
            }

            if (useFestiveLighting)
            {
                AddInternal(seasonalLighting = new MainMenuSeasonalLighting { Depth = float.MaxValue });
                AddInternal(sideFlashes = new SeasonalMenuSideFlashes());
                kiaiFountains = Empty();
            }
            else
            {
                seasonalLighting = Empty();
                AddInternal(sideFlashes = new MenuSideFlashes());
                AddInternal(kiaiFountains = new KiaiMenuFountains());
            }

            bool legacy = legacyMenuEnabled.Value;
            if (sideFlashes != null)
                sideFlashes.Alpha = legacy ? 0 : 1;
            if (seasonalLighting != null)
                seasonalLighting.Alpha = legacy ? 0 : 1;
            if (kiaiFountains != null)
                kiaiFountains.Alpha = legacy ? 0 : 1;

            if (backgroundReady)
                updateBackgroundState();
        }

        private void updateBackgroundState()
        {
            float baseDim = useFestiveLighting ? 0.84f : 1;

            if (legacyMenuEnabled.Value)
            {
                ApplyToBackground(b => b.FadeColour(Color4.White, 500, Easing.OutSine));
                onlineMenuBanner.State.Value = Visibility.Hidden;
                return;
            }

            switch (Buttons.State)
            {
                case ButtonSystemState.Initial:
                case ButtonSystemState.Exit:
                    ApplyToBackground(b => b.FadeColour(OsuColour.Gray(baseDim), 500, Easing.OutSine));
                    onlineMenuBanner.State.Value = Visibility.Hidden;
                    break;

                default:
                    ApplyToBackground(b => b.FadeColour(OsuColour.Gray(baseDim * 0.8f), 500, Easing.OutSine));
                    onlineMenuBanner.State.Value = Visibility.Visible;
                    break;
            }
        }

        private void onLegacyMenuChanged(ValueChangedEvent<bool> e)
        {
            bool legacy = e.NewValue;

            Buttons.ReturnToTopOnIdle = !legacy;

            buttonsContainer.ClearTransforms();
            buttonsContainer.Position = Vector2.Zero;
            buttonsContainer.Alpha = legacy ? 0 : 1;

            bottomElementsFlow.Alpha = legacy ? 0 : 1;
            Buttons.Alpha = legacy ? 0 : 1;

            if (sideFlashes != null)
                sideFlashes.Alpha = legacy ? 0 : 1;
            if (seasonalLighting != null)
                seasonalLighting.Alpha = legacy ? 0 : 1;
            if (kiaiFountains != null)
                kiaiFountains.Alpha = legacy ? 0 : 1;

            legacyButtons.ClearTransforms();
            legacyButtons.Position = Vector2.Zero;
            legacyButtons.Alpha = legacy ? 1 : 0;
            legacyMusicControl.Alpha = legacy ? 1 : 0;
            legacySideFlashes.Alpha = legacy ? 1 : 0;

            if (legacy)
                legacyMenuTip.ShowNextTip();
            else
            {
                legacyMenuTip.HideTip();
                if (IsLoaded)
                    menuTipDisplay.ShowNextTip();
            }

            logoTarget?.Alpha = legacy ? 0 : 1;

            if (ownedLogo != null && this.IsCurrentScreen())
            {
                logoProxy?.Dispose();
                logoProxy = null;
                ownedLogo.ClearTransforms();
                ownedLogo.Alpha = legacy ? 0 : 1;

                if (legacy)
                {
                    Buttons.SetOsuLogo(null);
                    Buttons.State = ButtonSystemState.Initial;
                    legacyButtons.SetIdle(false);
                }
                else
                {
                    attachLogoToButtons(ownedLogo);
                    logoProxy = ownedLogo.ProxyToContainer(logoTarget);
                    Buttons.State = ButtonSystemState.TopLevel;
                }
            }

            if (backgroundReady)
                updateBackgroundState();
        }

        public void ReturnToOsuLogo()
        {
            if (legacyMenuEnabled.Value)
                legacyButtons.SetIdle(true);
            else
                Buttons.State = ButtonSystemState.Initial;
        }

        public override void OnEntering(ScreenTransitionEvent e)
        {
            base.OnEntering(e);

            backgroundReady = true;
            updateBackgroundState();

            ApplyToBackground(b => backgroundEditor.SetDefaultScreen(b as BackgroundScreenDefault));

            if (!legacyMenuEnabled.Value)
                Buttons.FadeInFromZero(500);
            else
            {
                legacyButtons.FadeInFromZero(500);
                legacyMenuTip.ShowNextTip();
            }

            if (e.Last is IntroScreen && musicController.TrackLoaded)
            {
                var track = musicController.CurrentTrack;

                // presume the track is the current beatmap's track. not sure how correct this assumption is but it has worked until now.
                if (!track.IsRunning)
                {
                    bool useSpecificOffset = ThemeMusic.UseSpecificOffset(Beatmap.Value, config);

                    Beatmap.Value.PrepareTrackForPreview(false, useSpecificOffset ? ThemeMusic.PREVIEW_OFFSET : null);

                    // Keep the start-from-beginning choice made in the intro if the custom theme stopped before the menu was entered.
                    if (useSpecificOffset && !config.Get<bool>(OsuSetting.ThemeMusicStartFromPreview))
                        track.RestartPoint = 0;

                    track.Restart();
                }
            }

            if (storage is OsuStorage osuStorage && osuStorage.Error != OsuStorageError.None)
                dialogOverlay?.Push(new StorageErrorDialog(osuStorage, osuStorage.Error));
        }

        [CanBeNull]
        private ScheduledDelegate mobileDisclaimerSchedule;

        private void attachLogoToButtons(OsuLogo logo)
        {
            Buttons.SetOsuLogo(logo);

            // copy out old action to avoid accidentally capturing logo.Action in closure, causing a self-reference loop.
            var previousAction = logo.Action;

            // we want to hook into logo.Action to display certain overlays, but also preserve the return value of the old action.
            // therefore pass the old action to onLogoClick, so that it can return that value.
            // this ensures that the OsuLogo sample does not play when it is not desired.
            logo.Action = () => !legacyMenuEnabled.Value && onLogoClick(previousAction);
        }

        protected override void LogoArriving(OsuLogo logo, bool resuming)
        {
            base.LogoArriving(logo, resuming);
            ownedLogo = logo;

            if (legacyMenuEnabled.Value)
            {
                logo.ClearTransforms();
                logo.Alpha = 0;
                logoTarget.Alpha = 0;
                Buttons.SetOsuLogo(null);
                logo.Action = () => false;

                if (resuming)
                {
                    legacyButtons.SetIdle(false);
                    this.FadeIn(FADE_IN_DURATION, Easing.OutQuint);
                    buttonsContainer.MoveTo(Vector2.Zero, FADE_IN_DURATION, Easing.OutQuint);
                    legacyButtons.MoveTo(Vector2.Zero, FADE_IN_DURATION, Easing.OutQuint);
                }
            }
            else
            {
                attachLogoToButtons(logo);

                logo.FadeColour(Color4.White, 100, Easing.OutQuint);
                logo.FadeIn(100, Easing.OutQuint);

                logoProxy = logo.ProxyToContainer(logoTarget);

                if (resuming)
                {
                    Buttons.State = ButtonSystemState.TopLevel;

                    this.FadeIn(FADE_IN_DURATION, Easing.OutQuint);
                    buttonsContainer.MoveTo(Vector2.Zero, FADE_IN_DURATION, Easing.OutQuint);
                    legacyButtons.ClearTransforms();
                    legacyButtons.Position = Vector2.Zero;

                    sideFlashes.Delay(FADE_IN_DURATION).FadeIn(64, Easing.InQuint);
                }
            }
        }

        private bool onLogoClick(Func<bool> originalAction)
        {
            triggerFirstInteractionOverlays();
            return originalAction?.Invoke() ?? false;
        }

        private void triggerFirstInteractionOverlays()
        {
            if (showMobileDisclaimer.Value)
            {
                mobileDisclaimerSchedule?.Cancel();
                mobileDisclaimerSchedule = Scheduler.AddDelayed(() =>
                {
                    dialogOverlay?.Push(new MobileDisclaimerDialog(() =>
                    {
                        showMobileDisclaimer.Value = false;
                        displayLoginIfApplicable();
                    }));
                }, 500);
            }
            else
                displayLoginIfApplicable();
        }

        private void displayLoginIfApplicable()
        {
            if (loginDisplayed.Value) return;

            // Only pop in when further auth is required to reduce user annoyance.
            if (api.State.Value != APIState.RequiresSecondFactorAuth)
                return;

            Scheduler.AddDelayed(() => login?.Show(), 500);
            loginDisplayed.Value = true;
        }

        protected override void LogoSuspending(OsuLogo logo)
        {
            ownedLogo = null;
            var seq = logo.FadeOut(300, Easing.InSine)
                          .ScaleTo(0.2f, 300, Easing.InSine);

            logoProxy?.Dispose();
            logoProxy = null;

            seq.OnComplete(_ => Buttons.SetOsuLogo(null));
            seq.OnAbort(_ => Buttons.SetOsuLogo(null));
        }

        protected override void LogoExiting(OsuLogo logo)
        {
            base.LogoExiting(logo);
            ownedLogo = null;

            logoProxy?.Dispose();
            logoProxy = null;
        }

        public override void OnSuspending(ScreenTransitionEvent e)
        {
            base.OnSuspending(e);

            backgroundEditor.Hide();

            Buttons.State = ButtonSystemState.EnteringMode;

            this.FadeOut(FADE_OUT_DURATION, Easing.InSine);
            buttonsContainer.MoveTo(new Vector2(-800, 0), FADE_OUT_DURATION, Easing.InSine);

            sideFlashes.FadeOut(64, Easing.OutQuint);

            if (legacyMenuEnabled.Value)
            {
                legacyButtons.FadeOut(FADE_OUT_DURATION, Easing.InSine);
                legacyButtons.MoveTo(new Vector2(-800, 0), FADE_OUT_DURATION, Easing.InSine);
                legacyMenuTip.HideTip(200);
            }

            bottomElementsFlow
                .ScaleTo(0.9f, 1000, Easing.OutQuint)
                .FadeOut(500, Easing.OutQuint);

            samplePlaybackDisabled.Value = true;
        }

        public override void OnResuming(ScreenTransitionEvent e)
        {
            base.OnResuming(e);

            ApplyToBackground(b => backgroundEditor.SetDefaultScreen(b as BackgroundScreenDefault));

            // Ensures any playing `ButtonSystem` samples are stopped when returning to MainMenu (as to not overlap with the 'back' sample)
            Buttons.StopSamplePlayback();
            reappearSampleSwoosh?.Play();

            ApplyToBackground(b => (b as BackgroundScreenDefault)?.Next());

            musicController.EnsurePlayingSomething();

            bottomElementsFlow.ScaleTo(1, 1000, Easing.OutQuint);

            samplePlaybackDisabled.Value = false;

            if (legacyMenuEnabled.Value)
            {
                bottomElementsFlow.FadeOut();
                legacyButtons.FadeIn(FADE_IN_DURATION, Easing.OutQuint);
                legacyButtons.MoveTo(Vector2.Zero, FADE_IN_DURATION, Easing.OutQuint);
                legacyButtons.SetIdle(true, instant: true);
                legacyMenuTip.ShowNextTip();
            }
            else
            {
                legacyButtons.ClearTransforms();
                legacyButtons.Position = Vector2.Zero;
                menuTipDisplay.ShowNextTip();
                bottomElementsFlow.FadeIn(1000, Easing.OutQuint);
            }

            updateBackgroundState();
        }

        public override bool OnExiting(ScreenExitEvent e)
        {
            bool requiresConfirmation =
                // we need to have a dialog overlay to confirm in the first place.
                dialogOverlay != null
                // if the dialog has already displayed and been accepted by the user, we are good.
                && !exitConfirmedViaDialog
                // Only require confirmation if there is either an ongoing operation or the user exited via a non-hold escape press.
                && (notifications.HasOngoingOperations || !exitConfirmedViaHoldOrClick);

            if (requiresConfirmation)
            {
                if (dialogOverlay.CurrentDialog is ConfirmExitDialog exitDialog)
                {
                    if (exitDialog.Buttons.OfType<PopupDialogOkButton>().FirstOrDefault() != null)
                        exitDialog.PerformOkAction();
                    else
                        exitDialog.Flash();
                }
                else
                {
                    dialogOverlay.Push(new ConfirmExitDialog(() =>
                    {
                        exitConfirmedViaDialog = true;
                        this.Exit();
                    }, () =>
                    {
                        holdToExitGameOverlay?.Abort();
                        Game.CancelRestartOnExit();
                    }));
                }

                return true;
            }

            Buttons.State = ButtonSystemState.Exit;
            OverlayActivationMode.Value = OverlayActivation.Disabled;

            songTicker.Hide();

            if (legacyMenuEnabled.Value)
            {
                legacyButtons.BeginExit();
                legacyMenuTip.HideTip(500);
            }

            this.FadeOut(3000);

            bottomElementsFlow
                .FadeOut(500, Easing.OutQuint);

            return base.OnExiting(e);
        }

        public void PresentBeatmap(WorkingBeatmap beatmap, RulesetInfo ruleset)
        {
            Logger.Log($"{nameof(MainMenu)} completing {nameof(PresentBeatmap)} with beatmap {beatmap} ruleset {ruleset}");

            Beatmap.Value = beatmap;
            Ruleset.Value = ruleset;

            Schedule(loadSongSelect);
        }

        public bool OnPressed(KeyBindingPressEvent<GlobalAction> e)
        {
            if (e.Repeat)
                return false;

            switch (e.Action)
            {
                case GlobalAction.Back:
                    // In the case of a host being able to exit, the back action is handled by ExitConfirmOverlay.
                    Debug.Assert(!host.CanExit);

                    return host.SuspendToBackground();
            }

            return false;
        }

        public void OnReleased(KeyBindingReleaseEvent<GlobalAction> e)
        {
        }

        private void loadSongSelect() => this.Push(new SoloSongSelect());

        /// <summary>
        /// Opens the manage screen, but only after the warning that its operations are permanent.
        /// </summary>
        private void presentManageScreen()
        {
            if (dialogOverlay == null)
            {
                this.Push(new ManageScreen());
                return;
            }

            dialogOverlay.Push(new ManageDisclaimerDialog(() => this.Push(new ManageScreen())));
        }

        private void loadQuickPlay() => this.Push(new ScreenIntro(MatchmakingPoolType.QuickPlay));

        private void loadRankedPlay() => this.Push(new ScreenIntro(MatchmakingPoolType.RankedPlay));

        private partial class MobileDisclaimerDialog : PopupDialog
        {
            public MobileDisclaimerDialog(Action confirmed)
            {
                HeaderText = ButtonSystemStrings.MobileDisclaimerHeader;
                BodyText = ButtonSystemStrings.MobileDisclaimerBody;

                Icon = FontAwesome.Solid.SmileBeam;

                Buttons = new PopupDialogButton[]
                {
                    new PopupDialogOkButton
                    {
                        Text = ButtonSystemStrings.MobileDisclaimerOkButton,
                        Action = confirmed,
                    },
                };
            }
        }

        /// <summary>
        /// Renders <see cref="MenuTipDisplay"/>'s tip texts in the legacy MenuTip layout and timing:
        /// </summary>
        private partial class LegacyMenuTip : CompositeDrawable
        {
            private readonly Func<LocalisableString> getNextTip;
            private OsuTextFlowContainer textFlow;
            private Bindable<bool> showMenuTips;
            private Bindable<bool> legacyMenuEnabled;

            public LegacyMenuTip(Func<LocalisableString> getNextTip)
            {
                this.getNextTip = getNextTip;

                Anchor = Anchor.BottomCentre;
                Origin = Anchor.TopCentre;
                Y = -52f;
                RelativeSizeAxes = Axes.X;
                AutoSizeAxes = Axes.Y;
                Padding = new MarginPadding { Horizontal = 16 };
                Alpha = 0;
                AlwaysPresent = true;
            }

            [BackgroundDependencyLoader]
            private void load(OsuConfigManager config)
            {
                showMenuTips = config.GetBindable<bool>(OsuSetting.MenuTips);
                legacyMenuEnabled = config.GetBindable<bool>(OsuSetting.LegacyMainMenu);

                InternalChild = textFlow = new OsuTextFlowContainer(s =>
                {
                    s.Font = LegacyFonts.Get(16 * 4 / 3f / LegacySkin.STABLE_MAGIC_SCALE_FACTOR);
                    s.Colour = Color4.White;
                    s.Shadow = true;
                })
                {
                    RelativeSizeAxes = Axes.X,
                    AutoSizeAxes = Axes.Y,
                    TextAnchor = Anchor.TopCentre,
                };
            }

            protected override void LoadComplete()
            {
                base.LoadComplete();

                showMenuTips.BindValueChanged(_ =>
                {
                    if (!legacyMenuEnabled.Value)
                        return;

                    if (showMenuTips.Value)
                        ShowNextTip();
                    else
                        HideTip(100);
                });

                if (legacyMenuEnabled.Value && showMenuTips.Value)
                    ShowNextTip();
            }

            public void ShowNextTip()
            {
                if (!IsLoaded)
                    return;

                ClearTransforms();

                if (!legacyMenuEnabled.Value || !showMenuTips.Value)
                {
                    Alpha = 0;
                    return;
                }

                LocalisableString tip = getNextTip();

                if (LocalisableString.IsNullOrEmpty(tip))
                {
                    Alpha = 0;
                    return;
                }

                textFlow.Text = tip;

                Alpha = 0;
                this.FadeInFromZero(1000)
                    .Then()
                    .Delay(11000)
                    .FadeOutFromOne(500);
            }

            public void HideTip(double duration = 0)
            {
                ClearTransforms();
                this.FadeOut(duration, Easing.OutQuint);
            }
        }
    }
}
