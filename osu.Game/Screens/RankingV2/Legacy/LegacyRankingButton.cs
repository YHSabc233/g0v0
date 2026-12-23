// Copyright (c) ppy Pty Ltd <contact@ppy.sh> & GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE & LICENCE-OSU file in the repository root for full licence text.

using System;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Extensions.ObjectExtensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Graphics.Textures;
using osu.Framework.Input.Bindings;
using osu.Framework.Input.Events;
using osu.Game.Audio;
using osu.Game.Input.Bindings;
using osu.Game.Online;
using osu.Game.Overlays.SkinEditor;
using osu.Game.Scoring;
using osu.Game.Skinning;
using osuTK;

namespace osu.Game.Screens.RankingV2.Legacy
{
    public abstract partial class LegacyRankingButton : CompositeDrawable, ISerialisableDrawable
    {
        public Action? Action { get; set; }

        private readonly string legacySpriteName;
        private readonly string pauseFallbackSpriteName;
        private readonly bool allowSkinCustomLegacySpriteOnNewLayout;

        private Sprite buttonSprite = null!;
        private PoolableSkinnableSample sample = null!;

        [Resolved]
        protected IBindable<IScoreInfo> Score { get; private set; } = null!;

        [Resolved]
        protected IResultsScreenV2? Results { get; private set; }

        [Resolved]
        protected SkinEditor? SkinEditor { get; private set; }

        [Resolved]
        private ISkinSource skin { get; set; } = null!;

        [Resolved]
        private SkinManager? skins { get; set; }

        [Resolved]
        private DefaultLegacySkin? defaultClassicSkin { get; set; }

        private ISkin? classicFallback => skins?.DefaultClassicSkin ?? defaultClassicSkin;

        protected LegacyRankingButton(string legacySpriteName, string pauseFallbackSpriteName, bool allowSkinCustomLegacySpriteOnNewLayout = false)
        {
            this.legacySpriteName = legacySpriteName;
            this.pauseFallbackSpriteName = pauseFallbackSpriteName;
            this.allowSkinCustomLegacySpriteOnNewLayout = allowSkinCustomLegacySpriteOnNewLayout;
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            InternalChildren =
            [
                buttonSprite = new Sprite(),
                // https://github.com/peppy/osu-stable-reference/blob/6b3838c41c4b8005cadf7db0b503ae967776d9f9/osu!/GameModes/Ranking/Ranking.cs#L895
                // https://github.com/peppy/osu-stable-reference/blob/6b3838c41c4b8005cadf7db0b503ae967776d9f9/osu!/GameModes/Ranking/Ranking.cs#L923
                sample = new PoolableSkinnableSample(new SampleInfo(@"menuhit")),
            ];

            updateTexture();
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            skin.SourceChanged += onSkinChanged;
            updateState();
            buttonSprite.FinishTransforms();
        }

        private void onSkinChanged() => Scheduler.AddOnce(updateTexture);

        private void updateTexture()
        {
            bool useNewLayout = (skin.GetConfig<SkinConfiguration.LegacySetting, decimal>(SkinConfiguration.LegacySetting.Version)?.Value
                                 ?? classicFallback?.GetConfig<SkinConfiguration.LegacySetting, decimal>(SkinConfiguration.LegacySetting.Version)?.Value
                                 ?? SkinConfiguration.LATEST_VERSION) > 1M;

            Texture? texture = null;

            if (!useNewLayout)
            {
                texture = skin.GetStableTexture(legacySpriteName) ?? classicFallback?.GetStableTexture(legacySpriteName);
            }
            else if (allowSkinCustomLegacySpriteOnNewLayout)
            {
                var customSource = skin.FindProvider(s => s != classicFallback && s.GetStableTexture(legacySpriteName) != null);
                texture = customSource?.GetStableTexture(legacySpriteName);
            }

            texture ??= skin.GetStableTexture(pauseFallbackSpriteName) ?? classicFallback?.GetStableTexture(pauseFallbackSpriteName);

            buttonSprite.Texture = texture;

            // sized from the texture rather than autosized: the drawn button is moved off this component's bounds (see ButtonOffset),
            // which would otherwise shrink the component to whatever is left below its origin.
            Size = texture?.DisplaySize ?? Vector2.Zero;
        }

        protected override void Dispose(bool isDisposing)
        {
            base.Dispose(isDisposing);

            if (skin.IsNotNull())
                skin.SourceChanged -= onSkinChanged;
        }

        protected override bool OnHover(HoverEvent e)
        {
            updateState();
            return IsAvailable;
        }

        protected override void OnHoverLost(HoverLostEvent e)
        {
            updateState();
            base.OnHoverLost(e);
        }

        protected override bool OnClick(ClickEvent e)
        {
            if (!IsAvailable)
                return false;

            if (Action != null)
            {
                Action.Invoke();
                sample.Play();
                return true;
            }

            if (Results?.ProgressAnimation() == false && !ActsWhileAnimating)
                return true;

            TriggerDefaultAction();
            sample.Play();
            return true;
        }

        protected virtual bool IsAvailable => true;

        internal bool IsShown => IsAvailable;

        /// <summary>
        /// Moves the drawn button (not this component, whose position belongs to the layout) vertically.
        /// </summary>
        protected float ButtonOffset
        {
            get => buttonSprite.Y;
            set => buttonSprite.Y = value;
        }

        // the drawn button may be moved off this component's own bounds.
        public override bool ReceivePositionalInputAt(Vector2 screenSpacePos) => buttonSprite.ReceivePositionalInputAt(screenSpacePos);

        protected virtual bool ActsWhileAnimating => false;

        protected virtual void TriggerDefaultAction()
        {
        }

        protected void UpdateAvailability()
        {
            if (IsLoaded)
                updateState();
        }

        private void updateState()
        {
            if (!IsAvailable)
            {
                buttonSprite.FadeTo(0, 120);
                return;
            }

            // https://github.com/peppy/osu-stable-reference/blob/6b3838c41c4b8005cadf7db0b503ae967776d9f9/osu!/GameModes/Ranking/Ranking.cs#L841
            // https://github.com/peppy/osu-stable-reference/blob/6b3838c41c4b8005cadf7db0b503ae967776d9f9/osu!/GameModes/Ranking/Ranking.cs#L868
            buttonSprite.FadeTo(IsHovered ? 1f : 0.7f, 200);
        }

        #region ISerialisableDrawable

        public bool UsesFixedAnchor { get; set; }

        #endregion
    }

    public partial class LegacyRankingRetryButton : LegacyRankingButton
    {
        private readonly IBindable<bool> allowRetry = new BindableBool();

        // https://github.com/peppy/osu-stable-reference/blob/6b3838c41c4b8005cadf7db0b503ae967776d9f9/osu!/GameModes/Ranking/Ranking.cs#L833
        public LegacyRankingRetryButton()
            : base(@"ranking-retry", @"pause-retry", allowSkinCustomLegacySpriteOnNewLayout: true)
        {
        }

        protected override void LoadComplete()
        {
            if (Results != null && SkinEditor == null)
            {
                allowRetry.BindTo(Results.AllowRetry);
                allowRetry.BindValueChanged(_ => UpdateAvailability());
            }

            base.LoadComplete();
        }

        protected override bool IsAvailable => SkinEditor != null || Results == null || allowRetry.Value;

        // Ranking.retry_OnClick: Progress, then retry regardless.
        protected override bool ActsWhileAnimating => true;

        protected override void TriggerDefaultAction() => Results?.Retry(quick: false);
    }

    /// <remarks>
    /// It also handles the save / export replay hotkeys, which the default results screen's replay button handles there.
    /// </remarks>
    public partial class LegacyRankingWatchReplayButton : LegacyRankingButton, IKeyBindingHandler<GlobalAction>
    {
        /// <summary>
        /// The spacing of buttons on the right edge (ranking layout).
        /// </summary>
        private const float button_spacing = 60 * LegacySkin.STABLE_MAGIC_SCALE_FACTOR;

        private readonly Bindable<DownloadState> replayState = new Bindable<DownloadState>();
        private readonly IBindable<bool> allowWatchingReplay = new BindableBool(true);
        private readonly IBindable<IScoreInfo> scoreCopy = new Bindable<IScoreInfo>();
        private ScoreDownloadTracker? downloadTracker;
        private bool exportWhenDownloaded;

        [Resolved]
        private ScoreManager? scoreManager { get; set; }

        [Resolved]
        private ScoreModelDownloader? scoreDownloader { get; set; }

        // https://github.com/peppy/osu-stable-reference/blob/6b3838c41c4b8005cadf7db0b503ae967776d9f9/osu!/GameModes/Ranking/Ranking.cs#L855-L860
        public LegacyRankingWatchReplayButton()
            : base(@"ranking-replay", @"pause-replay")
        {
        }

        protected override void LoadComplete()
        {
            if (Results != null && SkinEditor == null)
            {
                allowWatchingReplay.BindTo(Results.AllowWatchingReplay);
                allowWatchingReplay.BindValueChanged(_ => UpdateAvailability());
                replayState.BindValueChanged(_ =>
                {
                    UpdateAvailability();

                    if (exportWhenDownloaded && replayState.Value == DownloadState.LocallyAvailable && Score.Value is ScoreInfo downloaded)
                    {
                        exportWhenDownloaded = false;
                        scoreManager?.Export(downloaded);
                    }
                });

                scoreCopy.BindTo(Score);
                scoreCopy.BindValueChanged(onScoreChanged, true);
            }

            base.LoadComplete();
        }

        private void onScoreChanged(ValueChangedEvent<IScoreInfo> changed)
        {
            if (downloadTracker != null)
            {
                replayState.UnbindFrom(downloadTracker.State);
                RemoveInternal(downloadTracker, true);
                downloadTracker = null;
            }

            replayState.Value = DownloadState.Unknown;
            exportWhenDownloaded = false;

            if (changed.NewValue is ScoreInfo scoreInfo)
            {
                AddInternal(downloadTracker = new ScoreDownloadTracker(scoreInfo));
                ((IBindable<DownloadState>)replayState).BindTo(downloadTracker.State);
            }

            UpdateAvailability();
        }

        protected override bool IsAvailable
        {
            get
            {
                if (SkinEditor != null || Results == null)
                    return true;

                if (!allowWatchingReplay.Value)
                    return false;

                if (Score.Value is ScoreInfo scoreInfo)
                {
                    bool local = replayState.Value == DownloadState.LocallyAvailable;
                    bool busy = replayState.Value is DownloadState.Downloading or DownloadState.Importing;
                    return (local || scoreInfo.HasOnlineReplay) && !busy;
                }

                return true;
            }
        }

        protected override void TriggerDefaultAction() => Results?.WatchReplay();

        protected override void Update()
        {
            base.Update();

            // (replays, scores viewed from song select), replay then taking its slot. this does the same with a retry button laid out in
            // that slot just above.
            var retry = (Parent as Container)?.Children.OfType<LegacyRankingRetryButton>().FirstOrDefault(r =>
                r.Anchor == Anchor && r.Origin == Origin && Math.Abs(r.X - X) < 1 && Math.Abs(Y - r.Y - button_spacing) < 1);

            ButtonOffset = retry != null && !retry.IsShown ? -button_spacing : 0;
        }

        public bool OnPressed(KeyBindingPressEvent<GlobalAction> e)
        {
            if (e.Repeat || SkinEditor != null || Results == null || !allowWatchingReplay.Value || Score.Value is not ScoreInfo scoreInfo)
                return false;

            switch (e.Action)
            {
                case GlobalAction.SaveReplay:
                    if (replayState.Value == DownloadState.NotDownloaded && scoreInfo.HasOnlineReplay)
                        scoreDownloader?.Download(scoreInfo);
                    return true;

                case GlobalAction.ExportReplay:
                    if (replayState.Value == DownloadState.LocallyAvailable)
                        scoreManager?.Export(scoreInfo);
                    else if (scoreInfo.HasOnlineReplay)
                    {
                        exportWhenDownloaded = true;
                        if (replayState.Value == DownloadState.NotDownloaded)
                            scoreDownloader?.Download(scoreInfo);
                    }

                    return true;
            }

            return false;
        }

        public void OnReleased(KeyBindingReleaseEvent<GlobalAction> e)
        {
        }
    }
}
