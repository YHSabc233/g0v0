// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Sprites;
using osu.Game.Scoring;
using osu.Game.Skinning;

namespace osu.Game.Screens.RankingV2.Legacy
{
    public partial class LegacyRankingTitle : CompositeDrawable, ISerialisableDrawable
    {
        // Note that `IBindable<IScoreInfo>` is resolved as required but not used
        // in order to constrain the ability to place this skinnable component to the results screen.
        [BackgroundDependencyLoader]
        private void load(IBindable<IScoreInfo> _, ISkinSource skin, SkinManager? skins)
        {
            AutoSizeAxes = Axes.Both;

            var texture = skin.GetStableTexture(@"ranking-title") ?? skins?.DefaultClassicSkin.GetStableTexture(@"ranking-title");

            InternalChild = texture == null ? Empty() : new Sprite { Texture = texture };
        }

        #region ISerialisableDrawable

        public bool UsesFixedAnchor { get; set; }

        #endregion
    }
}
