// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Audio;
using osu.Framework.Audio.Sample;
using osu.Framework.Audio.Track;
using osu.Framework.Extensions.ObjectExtensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Graphics.Textures;
using osu.Framework.Input.Bindings;
using osu.Framework.Input.Events;
using osu.Game.Audio;
using osu.Game.Beatmaps;
using osu.Game.Beatmaps.ControlPoints;
using osu.Game.Graphics;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.Sprites;
using osu.Game.Input.Bindings;
using osu.Game.Localisation;
using osu.Game.Online.API;
using osu.Game.Online.Chat;
using osu.Game.Online.Rooms;
using osu.Game.Skinning;
using osu.Game.Skinning.Select;
using osuTK;
using osuTK.Graphics;
using osuTK.Input;

namespace osu.Game.Screens.Menu
{
    public partial class LegacyButtonSystem : CompositeDrawable, IKeyBindingHandler<GlobalAction>
    {
        public enum MenuTier
        {
            Main,
            Play
        }

        public event Action<ButtonSystemState>? StateChanged;

        public Action? OnEditBeatmap;
        public Action? OnEditSkin;
        public Action<UIEvent>? OnExit;
        public Action? OnBeatmapListing;
        public Action? OnSolo;
        public Action? OnSettings;
        public Action? OnMultiplayer;
        public Action? OnQuickPlay;
        public Action? OnRankedPlay;
        public Action? OnPlaylists;
        public Action<Room>? OnDailyChallenge;
        public Action? OnWake;

        public bool IsIdle { get; private set; } = true;
        public MenuTier CurrentTier { get; private set; } = MenuTier.Main;

        [Resolved]
        private ISkinSource skin { get; set; } = null!;

        [Resolved]
        private SkinManager skins { get; set; } = null!;

        [Resolved]
        private OsuGame? game { get; set; }

        /// <summary>
        /// Where the copyright in the corner leads.
        /// </summary>
        private const string project_url = @"https://github.com/GooGuTeam/g0v0";

        private Container contentContainer = null!;
        private LegacyCookie cookie = null!;
        private LegacyMenuVisualisation visualisation = null!;
        private SkinnableSound cookieHitSound = null!;
        private SkinnableSound menuBackSound = null!;
        private Box backgroundDim = null!;
        private Container libraryStatus = null!;

        private readonly List<LegacyMenuButton> mainTierButtons = new List<LegacyMenuButton>();
        private readonly List<LegacyMenuButton> playTierButtons = new List<LegacyMenuButton>();

        private LegacyMenuButton buttonPlay = null!;
        private LegacyMenuButton buttonEdit = null!;
        private LegacyMenuButton buttonOptions = null!;
        private LegacyMenuButton buttonExit = null!;

        private LegacyMenuButton buttonSolo = null!;
        private LegacyMenuButton buttonMulti = null!;
        private LegacyMenuButton buttonBack = null!;

        private DirectButton directButton = null!;
        private CopyrightButton copyright = null!;

        private double lastActivityTime;
        private const double idle_timeout = 6000;

        public LegacyButtonSystem()
        {
            RelativeSizeAxes = Axes.Both;
        }

        private Texture? getStableTexture(string name) => skin.GetStableTexture(name) ?? skins.DefaultClassicSkin.GetStableTexture(name);

        [BackgroundDependencyLoader]
        private void load(IAPIProvider api, BeatmapManager beatmaps)
        {
            InternalChild = new DrawSizePreservingFillContainer
            {
                TargetDrawSize = new Vector2(640, 480),
                RelativeSizeAxes = Axes.Both,
                Child = contentContainer = new Container
                {
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    RelativeSizeAxes = Axes.Both,
                    Children = new Drawable[]
                    {
                        cookieHitSound = new SkinnableSound(new SampleInfo(@"menuhit")),
                        menuBackSound = new SkinnableSound(new SampleInfo(@"menuback")),
                        backgroundDim = new Box
                        {
                            RelativeSizeAxes = Axes.Both,
                            Colour = Color4.Black,
                        },
                        new Box
                        {
                            RelativeSizeAxes = Axes.X,
                            Height = 54,
                            Colour = new Color4(0, 0, 0, 0.4f),
                        },
                        new Box
                        {
                            Anchor = Anchor.BottomLeft,
                            Origin = Anchor.BottomLeft,
                            RelativeSizeAxes = Axes.X,
                            Height = 54,
                            Colour = new Color4(0, 0, 0, 0.4f),
                        },
                        new LegacyFooterUser
                        {
                            Position = new Vector2(3, 2),
                            Scale = new Vector2(1 / 1.6f),
                        },
                        libraryStatus = new Container
                        {
                            Position = new Vector2(212, 0),
                            AutoSizeAxes = Axes.Both,
                            Children = new Drawable[]
                            {
                                new OsuSpriteText
                                {
                                    Font = OsuFont.Inter.With(size: 14),
                                    Text = UserInterfaceStrings.LegacyBeatmapCount(beatmaps.GetAllUsableBeatmapSets().Sum(set => set.Beatmaps.Count)),
                                    Shadow = true,
                                },
                                new OsuSpriteText
                                {
                                    Y = 14,
                                    Font = OsuFont.Inter.With(size: 12),
                                    Text = api.IsLoggedIn ? string.Empty : UserInterfaceStrings.LegacyOnlinePrompt,
                                    Shadow = true,
                                },
                            },
                        },
                        // Direct button on right edge
                        directButton = new DirectButton
                        {
                            Action = () =>
                            {
                                recordActivity();
                                OnBeatmapListing?.Invoke();
                            },
                        },
                        visualisation = new LegacyMenuVisualisation
                        {
                            Anchor = Anchor.Centre,
                            Origin = Anchor.Centre,
                        },
                        // Main tier buttons
                        buttonPlay = new LegacyMenuButton(@"play", new Vector2(-100f, -125f))
                        {
                            Action = () =>
                            {
                                recordActivity();
                                ChangeTier(MenuTier.Play);
                            }
                        },
                        buttonEdit = new LegacyMenuButton(@"edit", new Vector2(-100f, -60f))
                        {
                            Action = () =>
                            {
                                recordActivity();
                                OnEditBeatmap?.Invoke();
                            }
                        },
                        buttonOptions = new LegacyMenuButton(@"options", new Vector2(-100f, 5f))
                        {
                            Action = () =>
                            {
                                recordActivity();
                                OnSettings?.Invoke();
                            }
                        },
                        buttonExit = new LegacyMenuButton(@"exit", new Vector2(-100f, 70f))
                        {
                            ActionWithEvent = e =>
                            {
                                recordActivity();
                                OnExit?.Invoke(e);
                            }
                        },
                        // Play tier buttons
                        buttonSolo = new LegacyMenuButton(@"freeplay", new Vector2(-100f, -92.5f))
                        {
                            Action = () =>
                            {
                                recordActivity();
                                OnSolo?.Invoke();
                            }
                        },
                        buttonMulti = new LegacyMenuButton(@"multiplayer", new Vector2(-100f, -27.5f))
                        {
                            Action = () =>
                            {
                                recordActivity();
                                OnMultiplayer?.Invoke();
                            }
                        },
                        buttonBack = new LegacyMenuButton(@"back", new Vector2(-100f, 37.5f))
                        {
                            Action = () =>
                            {
                                recordActivity();
                                ChangeTier(MenuTier.Main);
                            }
                        },
                        // Cookie (the menu circle button)
                        cookie = new LegacyCookie(visualisation)
                        {
                            Action = onCookieClicked
                        },
                        // Menu-copyright, in the bottom left corner above everything and shown when idle too; clicking it opens the
                        copyright = new CopyrightButton
                        {
                            Anchor = Anchor.BottomLeft,
                            Origin = Anchor.BottomLeft,
                            Position = new Vector2(2, -2),
                            Texture = getStableTexture(@"menu-copyright"),
                            Action = () => game?.OpenUrlExternally(project_url, LinkWarnMode.AlwaysWarn),
                        },
                    }
                }
            };

            mainTierButtons.AddRange(new[] { buttonPlay, buttonEdit, buttonOptions, buttonExit });
            playTierButtons.AddRange(new[] { buttonSolo, buttonMulti, buttonBack });

            SetIdle(true, instant: true);
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();
            recordActivity();
            skin.SourceChanged += onSkinChanged;
        }

        private void onSkinChanged() => Scheduler.AddOnce(updateSkin);

        private void updateSkin()
        {
            directButton.UpdateSkin();
            copyright.Texture = getStableTexture(@"menu-copyright");
            cookie.UpdateSkin();
        }

        private void onCookieClicked()
        {
            recordActivity();

            if (IsIdle)
            {
                // CheckIdle plays the cookie's hit sound when waking the menu; otherwise the triggered button plays its own.
                cookieHitSound.Play();
                SetIdle(false, instant: false);
            }
            else
            {
                if (CurrentTier == MenuTier.Main)
                    buttonPlay.TriggerClick();
                else
                    buttonSolo.TriggerClick();
            }
        }

        public void ChangeTier(MenuTier tier)
        {
            if (CurrentTier == tier)
                return;

            bool movingUp = tier < CurrentTier;
            CurrentTier = tier;

            if (tier == MenuTier.Main)
            {
                foreach (var b in playTierButtons)
                    b.TransitionOut(movingUp);

                foreach (var b in mainTierButtons)
                    b.TransitionIn(movingUp);

                StateChanged?.Invoke(ButtonSystemState.TopLevel);
            }
            else
            {
                foreach (var b in mainTierButtons)
                    b.TransitionOut(movingUp);

                foreach (var b in playTierButtons)
                    b.TransitionIn(movingUp);

                StateChanged?.Invoke(ButtonSystemState.Play);
            }
        }

        public void SetIdle(bool idle, bool instant = false)
        {
            bool wasIdle = IsIdle;
            IsIdle = idle;

            if (!idle)
            {
                recordActivity();

                if (wasIdle)
                    OnWake?.Invoke();
            }

            backgroundDim.FadeTo(idle ? 0 : 0.6f, instant ? 0 : 500);
            libraryStatus.FadeTo(idle ? 0 : 1, instant ? 0 : 500);

            if (IsIdle)
            {
                cookie.MoveTo(Vector2.Zero, instant ? 0 : 2000, Easing.Out);

                foreach (var b in mainTierButtons.Concat(playTierButtons))
                    b.SlideOut(instant);

                StateChanged?.Invoke(ButtonSystemState.Initial);
            }
            else
            {
                cookie.MoveTo(new Vector2(-120f, 0f), 400, Easing.Out);

                CurrentTier = MenuTier.Main;

                foreach (var b in playTierButtons)
                    b.SlideOut(true);

                foreach (var b in mainTierButtons)
                    b.SlideIn();

                StateChanged?.Invoke(ButtonSystemState.TopLevel);
            }
        }

        public void BeginExit()
        {
            foreach (var b in mainTierButtons.Concat(playTierButtons))
                b.FadeAway();

            cookie.Exiting = true;
        }

        private void recordActivity()
        {
            if (Clock != null)
                lastActivityTime = Time.Current;
        }

        protected override void Update()
        {
            base.Update();

            if (!IsIdle && Time.Current - lastActivityTime > idle_timeout)
                SetIdle(true, instant: false);
        }

        protected override bool OnMouseMove(MouseMoveEvent e)
        {
            recordActivity();
            return base.OnMouseMove(e);
        }

        protected override bool OnKeyDown(KeyDownEvent e)
        {
            if (e.Repeat)
                return false;

            recordActivity();

            if (e.ControlPressed || e.AltPressed || e.SuperPressed)
                return false;

            if (e.Key == Key.P)
            {
                if (IsIdle)
                    SetIdle(false);
                else if (CurrentTier == MenuTier.Main)
                    buttonPlay.TriggerClick();
                else
                    buttonSolo.TriggerClick();
                return true;
            }

            if (e.Key == Key.E)
            {
                if (IsIdle)
                    SetIdle(false);
                buttonEdit.TriggerClick();
                return true;
            }

            if (e.Key == Key.O)
            {
                if (IsIdle)
                    SetIdle(false);
                buttonOptions.TriggerClick();
                return true;
            }

            return base.OnKeyDown(e);
        }

        public bool OnPressed(KeyBindingPressEvent<GlobalAction> e)
        {
            if (e.Repeat)
                return false;

            recordActivity();

            switch (e.Action)
            {
                case GlobalAction.Back:
                    if (CurrentTier == MenuTier.Play)
                    {
                        menuBackSound.Play();
                        ChangeTier(MenuTier.Main);
                        return true;
                    }

                    if (!IsIdle)
                    {
                        menuBackSound.Play();
                        SetIdle(true);
                        return true;
                    }

                    // Delegate exit from the idle state to HoldToExitGameOverlay (desktop) or MainMenu.OnPressed (mobile).
                    return false;

                case GlobalAction.Select:
                    cookie.TriggerClick();
                    return true;
            }

            return false;
        }

        public void OnReleased(KeyBindingReleaseEvent<GlobalAction> e)
        {
        }

        protected override void Dispose(bool isDisposing)
        {
            if (skin.IsNotNull())
                skin.SourceChanged -= onSkinChanged;

            base.Dispose(isDisposing);
        }

        internal partial class DirectButton : ClickableContainer
        {
            [Resolved]
            private ISkinSource skin { get; set; } = null!;

            [Resolved]
            private SkinManager skins { get; set; } = null!;

            [Resolved]
            private AudioManager audio { get; set; } = null!;

            private Sprite baseSprite = null!;
            private Sprite overSprite = null!;

            private ISample? hoverSample;
            private ISample? clickSample;

            public DirectButton()
            {
                Anchor = Anchor.CentreRight;
                Origin = Anchor.CentreRight;
                Position = Vector2.Zero;
                Scale = new Vector2(1 / LegacySkin.STABLE_MAGIC_SCALE_FACTOR);
                AutoSizeAxes = Axes.Both;
            }

            [BackgroundDependencyLoader]
            private void load()
            {
                Children = new Drawable[]
                {
                    baseSprite = new Sprite
                    {
                        Anchor = Anchor.CentreRight,
                        Origin = Anchor.CentreRight,
                    },
                    overSprite = new Sprite
                    {
                        Anchor = Anchor.CentreRight,
                        Origin = Anchor.CentreRight,
                        Alpha = 0,
                    },
                };

                UpdateSkin();
            }

            public void UpdateSkin()
            {
                Texture? getTex(string name) => skin.GetStableTexture(name) ?? skins.DefaultClassicSkin.GetStableTexture(name);

                baseSprite.Texture = getTex(@"menu-osudirect");
                overSprite.Texture = getTex(@"menu-osudirect-over") ?? baseSprite.Texture;

                hoverSample = resolveSample(@"menu-direct-hover", @"menuclick");
                clickSample = resolveSample(@"menu-direct-click", @"menuhit");
            }

            private ISample? resolveSample(string primary, string fallback) =>
                skin.GetSample(new SampleInfo(primary))
                ?? skin.GetSample(new SampleInfo(fallback))
                ?? audio.Samples.Get(primary)
                ?? audio.Samples.Get(fallback);

            protected override bool OnHover(HoverEvent e)
            {
                if (!Enabled.Value)
                    return base.OnHover(e);

                overSprite.FadeIn(140);
                hoverSample?.Play();
                return true;
            }

            protected override void OnHoverLost(HoverLostEvent e)
            {
                base.OnHoverLost(e);
                overSprite.FadeOut(140);
            }

            protected override bool OnClick(ClickEvent e)
            {
                if (!Enabled.Value)
                    return false;

                clickSample?.Play();
                return base.OnClick(e);
            }
        }

        private partial class CopyrightButton : ClickableContainer
        {
            private static readonly Color4 hover_colour = new Color4(255, 179, 59, 255);

            private readonly Sprite sprite;

            public Texture? Texture
            {
                set => sprite.Texture = value;
            }

            public CopyrightButton()
            {
                AutoSizeAxes = Axes.Both;
                Scale = new Vector2(1 / LegacySkin.STABLE_MAGIC_SCALE_FACTOR);
                Child = sprite = new Sprite
                {
                    Anchor = Anchor.BottomLeft,
                    Origin = Anchor.BottomLeft,
                };
            }

            protected override bool OnHover(HoverEvent e)
            {
                sprite.FadeColour(hover_colour, 100);
                sprite.ScaleTo(1.15f, 180, Easing.Out)
                      .Then().ScaleTo(1.05f, 180, Easing.In)
                      .Then().ScaleTo(1.1f, 180, Easing.Out)
                      .Then().ScaleTo(1.07f, 180, Easing.In)
                      .Then().ScaleTo(1.085f, 180, Easing.Out);
                return true;
            }

            protected override void OnHoverLost(HoverLostEvent e)
            {
                sprite.FadeColour(Color4.White, 400);
                sprite.ScaleTo(1, 600, Easing.Out);
                base.OnHoverLost(e);
            }
        }

        private partial class LegacyCookie : BeatSyncedContainer
        {
            private const float hover_radius = 150;

            private const float visualisation_radius = 150;

            /// <summary>
            /// The cookie's place while the menu is open; the spectrum fades as the cookie moves there.
            /// </summary>
            private const float open_x = -120;

            private const double frame_length = 1000 / 60.0;

            public Action? Action { get; set; }

            /// <summary>
            /// Set when the game is exiting: the cookie then shrinks, turns and fades out.
            /// </summary>
            public bool Exiting { get; set; }

            private readonly LegacyMenuVisualisation visualisation;

            [Resolved]
            private ISkinSource skin { get; set; } = null!;

            [Resolved]
            private SkinManager skins { get; set; } = null!;

            [Resolved]
            private TextureStore textures { get; set; } = null!;

            private Sprite baseCookie = null!;
            private Sprite glowCookie = null!;
            private Container lazerCookie = null!;
            private CookieLogo lazerLogo = null!;
            private Container ripples = null!;
            private Texture? shockwaveTexture;
            private SkinnableSound heartbeatSound = null!;

            private float hoverBonus;
            private float progress;
            private float audioVelocityAverage;
            private float menuAlpha = 1;
            private float savedProgressMultiplier = 1;

            public LegacyCookie(LegacyMenuVisualisation visualisation)
            {
                this.visualisation = visualisation;

                Anchor = Anchor.Centre;
                Origin = Anchor.Centre;
                Size = new Vector2(337.5f);
            }

            public override bool ReceivePositionalInputAt(Vector2 screenSpacePos)
            {
                var localPos = ToLocalSpace(screenSpacePos) - DrawSize / 2f;
                float radius = hover_radius * lazerCookie.Scale.X;
                return localPos.LengthSquared <= radius * radius;
            }

            [BackgroundDependencyLoader]
            private void load()
            {
                Children = new Drawable[]
                {
                    heartbeatSound = new SkinnableSound(new SampleInfo(@"heartbeat")),
                    ripples = new Container
                    {
                        Anchor = Anchor.Centre,
                        Origin = Anchor.Centre,
                        RelativeSizeAxes = Axes.Both,
                    },
                    baseCookie = new Sprite
                    {
                        Anchor = Anchor.Centre,
                        Origin = Anchor.Centre,
                        RelativeSizeAxes = Axes.Both,
                    },
                    // The second cookie copy, not the shockwave.
                    glowCookie = new Sprite
                    {
                        Anchor = Anchor.Centre,
                        Origin = Anchor.Centre,
                        RelativeSizeAxes = Axes.Both,
                        Alpha = 0,
                    },
                    lazerCookie = new InputlessContainer
                    {
                        Anchor = Anchor.Centre,
                        Origin = Anchor.Centre,
                        RelativeSizeAxes = Axes.Both,
                        Alpha = 0,
                        Child = lazerLogo = new CookieLogo
                        {
                            Anchor = Anchor.Centre,
                            Triangles = true,
                            Ripple = false,
                        },
                    },
                };

                UpdateSkin();
            }

            public void UpdateSkin()
            {
                // a skin's own menu-osu; the classic skin's stands in for no skin's.
                var provider = skin.FindProvider(s => s.GetTexture(@"menu-osu") != null);
                Texture? cookieTex = provider == null || provider == skins.DefaultClassicSkin ? null : provider.GetStableTexture(@"menu-osu");

                shockwaveTexture = skin.GetStableTexture(@"menu-osu-shockwave") ?? skins.DefaultClassicSkin.GetStableTexture(@"menu-osu-shockwave");

                baseCookie.Texture = cookieTex;
                glowCookie.Texture = cookieTex;
                baseCookie.Alpha = cookieTex == null ? 0 : 1;
                lazerCookie.Alpha = cookieTex == null ? 1 : 0;
            }

            protected override void Update()
            {
                base.Update();

                float frameRatio = (float)(Time.Elapsed / frame_length);

                if (Exiting)
                {
                    hoverBonus -= frameRatio * 0.003f;
                    Rotation += float.RadiansToDegrees(frameRatio * 0.001f);
                    Alpha = Math.Max(0, Alpha - frameRatio * 0.002f);
                }
                else if (IsHovered || hoverBonus < 0)
                    hoverBonus = Math.Min(hoverBonus + 0.012f * frameRatio, 0.1f);
                else
                    hoverBonus = Math.Max(hoverBonus - 0.012f * frameRatio, 0);

                var track = BeatSyncSource.Clock;
                bool playing = track?.IsRunning == true;
                bool kiai = playing && EffectPoint.KiaiMode;

                var amplitudes = BeatSyncSource.CurrentAmplitudes;
                float level = (amplitudes.LeftChannel + amplitudes.RightChannel) * 32768;

                float loudness = kiai ? 1 : 0.6f + Math.Clamp((level - 30000) / 35536, 0, 1) * 0.4f;
                float audioVelocity = level / 65536;

                float averageDecay = MathF.Pow(0.9f, frameRatio);
                audioVelocityAverage = audioVelocityAverage * averageDecay + (1 - averageDecay) * audioVelocity;

                float alphaDecay = MathF.Pow(0.8f, frameRatio);
                menuAlpha = menuAlpha * alphaDecay + (1 - alphaDecay) * loudness;

                float beatProgress = 0.5f;

                if (!playing)
                    beatProgress = (float)(Time.Current % 1000 / 1000);
                else if (TimingPoint.BeatLength > 0)
                    beatProgress = (float)(((track!.CurrentTime - TimingPoint.Time) % TimingPoint.BeatLength + TimingPoint.BeatLength) % TimingPoint.BeatLength / TimingPoint.BeatLength);

                float velocityKick = 1 - (audioVelocity - audioVelocityAverage) / 0.5f;
                float progressDecay = MathF.Pow(0.5f, frameRatio);
                progress = progress * progressDecay + Math.Clamp(1 - (beatProgress * 0.5f + velocityKick * 0.5f), 0, 1) * (1 - progressDecay);

                baseCookie.Scale = lazerCookie.Scale = new Vector2(easeOutQuad(progress, 1.05f + hoverBonus, 1 + hoverBonus));

                if (lazerLogo.DrawWidth > 0)
                    lazerLogo.Scale = new Vector2(DrawWidth / lazerLogo.DrawWidth * 510 / 540f);

                glowCookie.Alpha = baseCookie.Texture == null ? 0 : easeOutQuad(progress, kiai ? 0.1f : 0.4f, 0) * savedProgressMultiplier;
                glowCookie.Scale = new Vector2(easeOutQuad(progress, 1.05f + hoverBonus, 1.08f + hoverBonus));
                glowCookie.Blending = kiai ? BlendingParameters.Additive : BlendingParameters.Inherit;

                visualisation.Position = Position;
                visualisation.Radius = easeInQuad(1 - progress, 1.05f + hoverBonus, 1.08f + hoverBonus) * visualisation_radius;
                visualisation.VisualisationAlpha = (1 - X / open_x * 0.7f) * (kiai ? 1 : 0.7f) * Alpha;
            }

            /// <summary>
            /// Quadratic ease-out over a unit duration.
            /// </summary>
            private static float easeOutQuad(float t, float start, float end) => start + (end - start) * t * (2 - t);

            /// <summary>
            /// Quadratic ease-in over a unit duration.
            /// </summary>
            private static float easeInQuad(float t, float start, float end) => start + (end - start) * t * t;

            protected override void OnNewBeat(int beatIndex, TimingControlPoint timingPoint, EffectControlPoint effectPoint, ChannelAmplitudes amplitudes)
            {
                base.OnNewBeat(beatIndex, timingPoint, effectPoint, amplitudes);

                savedProgressMultiplier = menuAlpha;

                if (IsHovered && !Exiting)
                    heartbeatSound.Play();

                generateRipple();
            }

            private void generateRipple()
            {
                if (shockwaveTexture == null || Exiting)
                    return;

                var ripple = new Sprite
                {
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    RelativeSizeAxes = Axes.Both,
                    Texture = shockwaveTexture,
                    Blending = BlendingParameters.Additive,
                    Alpha = 0.1f * menuAlpha,
                    Scale = lazerCookie.Scale,
                };

                ripples.Add(ripple);

                ripple.FadeOut(1000);
                ripple.ScaleTo(lazerCookie.Scale * 1.4f, 1000, Easing.Out).Expire();
            }

            protected override bool OnHover(HoverEvent e) => true;

            protected override bool OnClick(ClickEvent e)
            {
                hoverBonus -= 0.08f;
                Action?.Invoke();
                return true;
            }

            /// <summary>
            /// The main menu's logo without its own spectrum, which menu draws itself around the cookie.
            /// </summary>
            private partial class CookieLogo : OsuLogo
            {
                protected override MenuLogoVisualisation CreateMenuLogoVisualisation() => new HiddenVisualisation();

                private partial class HiddenVisualisation : MenuLogoVisualisation
                {
                    public override bool IsPresent => false;
                }
            }

            /// <summary>
            /// The cookie takes the clicks and hovers, not the logo in it.
            /// </summary>
            private partial class InputlessContainer : Container
            {
                public override bool PropagatePositionalInputSubTree => false;

                public override bool PropagateNonPositionalInputSubTree => false;
            }
        }
    }
}
