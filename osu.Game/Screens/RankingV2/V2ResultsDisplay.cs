// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Game.Scoring;
using osu.Game.Screens.Ranking;
using osu.Game.Skinning;

namespace osu.Game.Screens.RankingV2
{
    /// <summary>
    /// The large score and rank ring layout as one skin component: the panel of the presented score, with its footer below.
    /// It fills the screen unless resized.
    /// </summary>
    public partial class V2ResultsDisplay : CompositeDrawable, ISerialisableDrawable, IResultsDisplay
    {
        public bool CanBePlaced(IEnumerable<ISerialisableDrawable> components) => components.All(c => c is not DefaultResultsDisplay and not V2ResultsDisplay);

        private readonly Bindable<ScoreInfo?> selectedScore = new Bindable<ScoreInfo?>();
        private readonly BindableBool detailsVisible = new BindableBool();
        private readonly BindableBool leaderboardVisible = new BindableBool();

        private IResultsScreenV2 results = null!;
        private Container panelContainer = null!;
        private V2ResultsPanel? panel;
        private V2ResultsPanel? pendingPanel;
        private bool playedFlair;

        public V2ResultsDisplay()
        {
            RelativeSizeAxes = Axes.Both;
        }

        [BackgroundDependencyLoader]
        private void load(IResultsScreenV2 results)
        {
            // requiring the results screen keeps this component out of other skinnable screens' toolboxes.
            this.results = results;

            ((IBindable<ScoreInfo?>)selectedScore).BindTo(results.SelectedScore);

            V2ResultsFooter footer;

            InternalChild = new GridContainer
            {
                RelativeSizeAxes = Axes.Both,
                RowDimensions =
                [
                    new Dimension(),
                    new Dimension(GridSizeMode.Absolute, V2ResultsFooter.DESIGN_HEIGHT),
                ],
                Content = new[]
                {
                    new Drawable[]
                    {
                        panelContainer = new Container { RelativeSizeAxes = Axes.Both },
                    },
                    new Drawable[]
                    {
                        footer = new V2ResultsFooter
                        {
                            SelectedScore = { BindTarget = selectedScore },
                            AllowWatchingReplay = results.AllowWatchingReplay.Value,
                            BackAction = results.Back,
                            RankingAction = () => panel?.ToggleLeaderboard(),
                            DetailsAction = () => panel?.ToggleDetails(),
                            RetryAction = results.AllowRetry.Value ? () => results.Retry(quick: false) : null,
                        },
                    },
                },
            };

            footer.DetailsVisible.BindTo(detailsVisible);
            footer.LeaderboardVisible.BindTo(leaderboardVisible);
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            selectedScore.BindValueChanged(s => showPanel(s.NewValue), true);
        }

        private void showPanel(ScoreInfo? score)
        {
            leaderboardVisible.Value = false;
            detailsVisible.Value = false;

            panelContainer.Clear();
            panel = null;
            pendingPanel = null;

            if (score == null)
                return;

            // only the played score's first appearance plays the full flair.
            bool withFlair = !playedFlair && ReferenceEquals(score, results.PlayedScore) && results.ShowFlair;
            playedFlair |= withFlair;

            var newPanel = new V2ResultsPanel(score, withFlair);
            newPanel.DetailsVisible.BindTo(detailsVisible);
            newPanel.LeaderboardVisible.BindTo(leaderboardVisible);

            pendingPanel = newPanel;

            // held aside until loaded, so the footer and the back button never reach into a half-built panel.
            LoadComponentAsync(newPanel, loaded =>
            {
                if (pendingPanel != loaded)
                    return;

                pendingPanel = null;
                panel = loaded;
                panelContainer.Add(loaded);
            });
        }

        public bool OnSelect()
        {
            panel?.ToggleDetails();
            return true;
        }

        public bool OnBack() => panel != null && (panel.CloseLeaderboard() || panel.CloseDetails());

        #region ISerialisableDrawable

        public bool UsesFixedAnchor { get; set; }

        #endregion
    }
}
