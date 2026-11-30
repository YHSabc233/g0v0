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

namespace osu.Game.Screens.RankingV2.Legacy
{
    public partial class LegacyRankingOnlineRanking : CompositeDrawable, ISerialisableDrawable
    {
        public const float PAGE_FRACTION = 0.875f;

        public bool CanBePlaced(IEnumerable<ISerialisableDrawable> components) => components.All(c => c is not LegacyRankingOnlineRanking);

        public bool CanBeScaled(Axes _) => false;

        /// <summary>
        /// Whether the dialog shows anything for the presented score.
        /// </summary>
        public bool IsShown => ranking?.IsShown == true;

        private readonly IBindable<ScoreInfo?> score = new Bindable<ScoreInfo?>();

        private LegacyOnlineRanking? ranking;

        public LegacyRankingOnlineRanking()
        {
            RelativeSizeAxes = Axes.X;
            Width = 1;
        }

        [BackgroundDependencyLoader]
        private void load(IResultsScreenV2 results)
        {
            // requiring the results screen keeps this component out of other skinnable screens' toolboxes.
            score.BindTo(results.SelectedScore);
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            score.BindValueChanged(s =>
            {
                ranking = s.NewValue == null ? null : new LegacyOnlineRanking(s.NewValue);
                InternalChild = ranking ?? Empty();
            }, true);
        }

        protected override void Update()
        {
            base.Update();

            float height = IsShown && Parent != null ? Parent.DrawHeight * PAGE_FRACTION : 0;

            Height = height;

            if (ranking != null)
                ranking.Height = height;
        }

        #region ISerialisableDrawable

        public bool UsesFixedAnchor { get; set; }

        #endregion
    }
}
