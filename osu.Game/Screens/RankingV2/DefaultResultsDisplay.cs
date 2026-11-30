// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Game.Screens.Ranking;
using osu.Game.Skinning;

namespace osu.Game.Screens.RankingV2
{
    /// <summary>
    /// The default results layout as one skin component: the carousel of score panels with their statistics and the button bar.
    /// It fills the screen unless resized.
    /// </summary>
    public partial class DefaultResultsDisplay : CompositeDrawable, ISerialisableDrawable, IResultsDisplay
    {
        public bool CanBePlaced(IEnumerable<ISerialisableDrawable> components) => components.All(c => c is not DefaultResultsDisplay and not V2ResultsDisplay);

        private ClassicResultsBody? body;

        public DefaultResultsDisplay()
        {
            RelativeSizeAxes = Axes.Both;
        }

        [BackgroundDependencyLoader]
        private void load(IResultsScreenV2 results)
        {
            // requiring the results screen keeps this component out of other skinnable screens' toolboxes.
            InternalChild = body = new ClassicResultsBody(results, results.AllowRetry.Value);
        }

        public bool OnSelect() => body?.OnSelect() == true;

        public bool OnBack() => body?.OnBack() == true;

        #region ISerialisableDrawable

        public bool UsesFixedAnchor { get; set; }

        #endregion
    }
}
