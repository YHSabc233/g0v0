// Copyright (c) ppy Pty Ltd <contact@ppy.sh> & GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE & LICENCE-OSU file in the repository root for full licence text.

using System.Collections.Generic;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Game.Localisation;
using osu.Game.Overlays.SkinEditor;
using osu.Game.Scoring;
using osu.Game.Screens.RankingV2.Argon;
using osu.Game.Screens.Select;
using osu.Game.Skinning;
using osuTK;

namespace osu.Game.Screens.RankingV2.Legacy
{
    public partial class LegacyOnlineRankingButton : CompositeDrawable, ISerialisableDrawable
    {
        public bool CanBePlaced(IEnumerable<ISerialisableDrawable> components) => components.All(c => c is not ArgonResultsFooter && c is not LegacyOnlineRankingButton);
        public bool CanBeScaled(Axes _) => false;

        private readonly IBindable<bool> hasOnlineRanking = new BindableBool(true);
        private readonly IBindable<bool> scrolledDown = new BindableBool();

        [BackgroundDependencyLoader]
        private void load(IBindable<IScoreInfo> _, IResultsScreenV2? results, SkinnableResultsView? view, SkinEditor? skinEditor)
        {
            // just a dummy BDL that requires `IBindable<IScoreInfo>`
            // this is done so that this component doesn't show up on other skinnable screens
            AutoSizeAxes = Axes.Both;

            // https://github.com/peppy/osu-stable-reference/blob/6b3838c41c4b8005cadf7db0b503ae967776d9f9/osu!/GameModes/Ranking/Ranking.cs#L878
            InternalChild = new LegacyDialogButton(ResultsScreenStrings.LegacyOnlineRankingButtonText, Colour4.BlueViolet,
                () => results?.ToggleOverlay(ResultsV2OverlayMode.OnlineRanking))
            {
                Origin = Anchor.TopLeft,
                ButtonSize = new Vector2(200, 30) * LegacySkin.STABLE_MAGIC_SCALE_FACTOR,
                LabelSize = 14 * 30 / 18f * LegacySkin.STABLE_MAGIC_SCALE_FACTOR,
            };

            if (results != null && skinEditor == null)
                hasOnlineRanking.BindTo(results.HasOnlineRanking);

            // like the, the button goes away as soon as the page scrolls, and comes back once it is scrolled all the way up.
            if (view != null && skinEditor == null)
                scrolledDown.BindTo(view.IsScrolledDown);
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            // the source bindables are changed on the update thread, which may happen while this component is still loading asynchronously.
            // value change callbacks mutate transforms, so they must only be registered once loading has completed.
            hasOnlineRanking.BindValueChanged(_ => updateVisibility(false), true);
            scrolledDown.BindValueChanged(_ => updateVisibility(true));
        }

        private void updateVisibility(bool animate)
        {
            float alpha = hasOnlineRanking.Value && !scrolledDown.Value ? 1 : 0;

            this.FadeTo(alpha, animate ? 200 : 0);
        }

        #region ISerialisableDrawable

        public bool UsesFixedAnchor { get; set; }

        #endregion
    }
}
