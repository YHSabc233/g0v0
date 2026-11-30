// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE-OSU file in the repository root for full licence text.

using System.Collections.Generic;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Game.Graphics;
using osu.Game.Graphics.UserInterface;
using osu.Game.Localisation;
using osu.Game.Online;
using osu.Game.Overlays.SkinEditor;
using osu.Game.Scoring;
using osu.Game.Screens.Footer;
using osu.Game.Screens.RankingV2.Legacy;
using osu.Game.Skinning;
using osuTK;

namespace osu.Game.Screens.RankingV2.Argon
{
    public partial class ArgonResultsFooter : CompositeDrawable, ISerialisableDrawable
    {
        public bool CanBePlaced(IEnumerable<ISerialisableDrawable> components) => components.All(c => c is not ArgonResultsFooter && c is not LegacyOnlineRankingButton);
        public bool CanBeMoved => false;
        public bool CanBeRotated => false;
        public bool CanBeScaled(Axes _) => false;

        private LeasedBindable<ScreenFooterContent?>? leasedFooterContent;

        public ArgonResultsFooter()
        {
            RelativeSizeAxes = Axes.X;
            Height = ScreenFooterButton.HEIGHT;
        }

        [Resolved]
        private OsuColour colours { get; set; } = null!;

        [Resolved]
        private IResultsScreenV2? results { get; set; }

        [Resolved]
        private IBindable<IScoreInfo>? score { get; set; }

        private readonly IBindable<ResultsV2OverlayMode> activeOverlay = new Bindable<ResultsV2OverlayMode>();
        private readonly IBindable<bool> allowRetry = new BindableBool();
        private readonly IBindable<bool> allowWatchingReplay = new BindableBool(true);
        private readonly Bindable<DownloadState> replayState = new Bindable<DownloadState>();
        private readonly IBindable<IScoreInfo> scoreCopy = new Bindable<IScoreInfo>();
        private ScoreDownloadTracker? downloadTracker;

        private ScreenFooterButton? rankingButton;
        private ScreenFooterButton? moreStatisticsButton;
        private ScreenFooterButton? catalogueButton;
        private ShearedButtonWithIcon? watchReplayButton;
        private ShearedButtonWithIcon? playAgainButton;

        [BackgroundDependencyLoader]
        private void load(SkinEditor? skinEditor)
        {
            Anchor = Anchor.BottomCentre;
            Origin = Anchor.BottomCentre;
            Y = 0;

            if (skinEditor == null)
            {
                if (results != null)
                {
                    activeOverlay.BindTo(results.ActiveOverlay);
                    allowRetry.BindTo(results.AllowRetry);
                    allowWatchingReplay.BindTo(results.AllowWatchingReplay);
                }

                if (score != null)
                    scoreCopy.BindTo(score);

                leasedFooterContent = results?.FooterContent.BeginLease(true);

                leasedFooterContent?.Value = ScreenFooterContent.Argon(
                    leftButtons: createLeftButtons,
                    rightButtons: createRightButtons);
            }
            else
            {
                // for toolbox preview purposes
                InternalChild = new FillFlowContainer
                {
                    AutoSizeAxes = Axes.Both,
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    Direction = FillDirection.Horizontal,
                    Spacing = new Vector2(7, 0),
                    ChildrenEnumerable = createLeftButtons()
                };
            }
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            if (leasedFooterContent == null)
                return;

            activeOverlay.BindValueChanged(_ => updateOverlayStates(), true);
            allowRetry.BindValueChanged(_ => updateRightButtonStates(), true);
            allowWatchingReplay.BindValueChanged(_ => updateRightButtonStates(), true);
            replayState.BindValueChanged(_ => updateRightButtonStates(), true);
            scoreCopy.BindValueChanged(onScoreChanged, true);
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

            if (changed.NewValue is ScoreInfo scoreInfo)
            {
                AddInternal(downloadTracker = new ScoreDownloadTracker(scoreInfo));
                ((IBindable<DownloadState>)replayState).BindTo(downloadTracker.State);
            }

            updateRightButtonStates();
        }

        private void updateOverlayStates()
        {
            if (rankingButton != null)
                rankingButton.OverlayState.Value = activeOverlay.Value == ResultsV2OverlayMode.Ranking ? Visibility.Visible : Visibility.Hidden;
            if (moreStatisticsButton != null)
                moreStatisticsButton.OverlayState.Value = activeOverlay.Value == ResultsV2OverlayMode.MoreStatistics ? Visibility.Visible : Visibility.Hidden;
            if (catalogueButton != null)
                catalogueButton.OverlayState.Value = activeOverlay.Value == ResultsV2OverlayMode.Catalogue ? Visibility.Visible : Visibility.Hidden;
        }

        private void updateRightButtonStates()
        {
            if (watchReplayButton != null)
            {
                bool busy = replayState.Value is DownloadState.Downloading or DownloadState.Importing;
                bool local = replayState.Value == DownloadState.LocallyAvailable;
                bool hasOnline = score?.Value is ScoreInfo s && s.HasOnlineReplay;
                bool available = allowWatchingReplay.Value && (score?.Value is not ScoreInfo || local || hasOnline);

                watchReplayButton.Enabled.Value = results != null && available && !busy;
                watchReplayButton.TooltipText = busy
                    ? ResultsScreenStrings.DownloadingReplay
                    : available
                        ? default
                        : ResultsScreenStrings.ReplayUnavailable;
            }

            if (playAgainButton != null)
            {
                playAgainButton.Enabled.Value = results != null && allowRetry.Value;
                playAgainButton.TooltipText = allowRetry.Value ? default : ResultsScreenStrings.RetryUnavailable;
            }
        }

        private IEnumerable<ScreenFooterButton> createLeftButtons()
        {
            ScreenFooterButton[] buttons =
            [
                rankingButton = new ScreenFooterButton
                {
                    Icon = OsuIcon.Ranking,
                    Text = ResultsScreenStrings.RankingFooterButtonText,
                    Action = () => results?.ToggleOverlay(ResultsV2OverlayMode.Ranking),
                    AccentColour = colours.Green1, // to match web ranking pages
                },
                moreStatisticsButton = new ScreenFooterButton
                {
                    Icon = OsuIcon.Information,
                    Text = ResultsScreenStrings.MoreStatisticsFooterButtonText,
                    Action = () => results?.ToggleOverlay(ResultsV2OverlayMode.MoreStatistics),
                    AccentColour = colours.Blue1, // to match web score pages
                },
                catalogueButton = new ScreenFooterButton
                {
                    Icon = OsuIcon.Folder,
                    Text = ResultsScreenStrings.CatalogueFooterButtonText,
                    Action = () => results?.ToggleOverlay(ResultsV2OverlayMode.Catalogue),
                    AccentColour = colours.Blue1, // to match web beatmap pages
                },
            ];

            updateOverlayStates();
            return buttons;
        }

        private IEnumerable<ShearedButton> createRightButtons()
        {
            ShearedButton[] buttons =
            [
                watchReplayButton = new ShearedButtonWithIcon
                {
                    Width = 150,
                    Text = ResultsScreenStrings.WatchReplayFooterButtonText,
                    Icon = OsuIcon.Reel,
                    Action = () => results?.WatchReplay(),
                    DarkerColour = colours.Lime3,
                    LighterColour = colours.Lime1,
                },
                playAgainButton = new ShearedButtonWithIcon
                {
                    Width = 150,
                    Text = ResultsScreenStrings.PlayAgainFooterButtonText,
                    Icon = OsuIcon.ArrowCycle,
                    Action = () => results?.Retry(),
                    DarkerColour = colours.Blue3,
                    LighterColour = colours.Blue1,
                }
            ];

            updateRightButtonStates();
            return buttons;
        }

        protected override void Dispose(bool isDisposing)
        {
            leasedFooterContent?.Return();

            base.Dispose(isDisposing);
        }

        #region ISerialisableDrawable

        public bool UsesFixedAnchor { get; set; } = true;

        #endregion
    }
}
