// Copyright (c) ppy Pty Ltd <contact@ppy.sh> & GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE & LICENCE-OSU file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Extensions.ObjectExtensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Cursor;
using osu.Framework.Graphics.Lines;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Localisation;
using osu.Game.Configuration;
using osu.Game.Localisation;
using osu.Game.Localisation.SkinComponents;
using osu.Game.Rulesets.Scoring;
using osu.Game.Scoring;
using osu.Game.Skinning;
using osuTK;

namespace osu.Game.Screens.RankingV2.Legacy
{
    /// <seealso href="https://github.com/peppy/osu-stable-reference/blob/6b3838c41c4b8005cadf7db0b503ae967776d9f9/osu!/GameModes/Ranking/Ranking.cs#L1043-L1141"/>
    public partial class LegacyRankingHealthGraph : CompositeDrawable, ISerialisableDrawable, IAnimatableSkinnable, IHasTooltip
    {
        public LocalisableString TooltipText { get; private set; }

        private Sprite frameSprite = null!;
        private Container graphContainer = null!;
        private Container passingContainer = null!;
        private Container failingContainer = null!;
        private SmoothPath passingPath = null!;
        private SmoothPath failingPath = null!;
        private Vector2 pathSize;

        [Resolved]
        private IBindable<IScoreInfo> score { get; set; } = null!;

        [Resolved]
        private ISkinSource skin { get; set; } = null!;

        [Resolved]
        private SkinManager? skins { get; set; }

        [Resolved]
        private DefaultLegacySkin? defaultClassicSkin { get; set; }

        private ISkin? classicFallback => skins?.DefaultClassicSkin ?? defaultClassicSkin;

        [BackgroundDependencyLoader]
        private void load()
        {
            AutoSizeAxes = Axes.Both;

            // https://github.com/peppy/osu-stable-reference/blob/6b3838c41c4b8005cadf7db0b503ae967776d9f9/osu!/GameModes/Ranking/Ranking.cs#L467
            var graphSize = new Vector2(186, 86) * LegacySkin.STABLE_MAGIC_SCALE_FACTOR;
            const float graph_path_radius = 3;
            pathSize = graphSize - 2 * new Vector2(graph_path_radius);

            InternalChildren =
            [
                frameSprite = new Sprite(),
                graphContainer = new Container
                {
                    Size = graphSize + new Vector2(2 * graph_path_radius, 0),
                    Children =
                    [
                        // Transition from green to red line (passing/failing) is implemented
                        // by having two copies of the graph path.
                        // One copy is masked to its upper half and is green,
                        // and the other copy is masked to its lower half and is red.
                        // This is different to stable which would colour individual segments of the line
                        // based whether the health value at the end of the line was below 0.5:
                        // https://github.com/peppy/osu-stable-reference/blob/6b3838c41c4b8005cadf7db0b503ae967776d9f9/osu!/GameModes/Ranking/Ranking.cs#L1090
                        passingContainer = new Container
                        {
                            RelativeSizeAxes = Axes.Both,
                            Masking = true,
                            Height = 0.5f,
                            Colour = Colour4.YellowGreen,
                            Child = passingPath = new SmoothPath
                            {
                                Anchor = Anchor.TopLeft,
                                Origin = Anchor.TopLeft,
                                PathRadius = graph_path_radius,
                            },
                        },
                        failingContainer = new Container
                        {
                            RelativePositionAxes = Axes.Y,
                            Y = 0.5f,
                            RelativeSizeAxes = Axes.Both,
                            Masking = true,
                            Height = 0.5f,
                            Colour = Colour4.Red,
                            Child = failingPath = new SmoothPath
                            {
                                Anchor = Anchor.BottomLeft,
                                PathRadius = graph_path_radius,
                            },
                        },
                    ],
                },
            ];

            passingPath.OriginPosition = failingPath.PositionInBoundingBox(new Vector2(-graph_path_radius, -graph_path_radius));
            failingPath.OriginPosition = failingPath.PositionInBoundingBox(new Vector2(-graph_path_radius, -graph_path_radius + graphSize.Y));

            applySkin();
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            skin.SourceChanged += onSkinChanged;
            score.BindValueChanged(_ => updateState(), true);
        }

        private void onSkinChanged() => Scheduler.AddOnce(applySkin);

        private void applySkin()
        {
            bool useNewLayout = (skin.GetConfig<SkinConfiguration.LegacySetting, decimal>(SkinConfiguration.LegacySetting.Version)?.Value
                                 ?? classicFallback?.GetConfig<SkinConfiguration.LegacySetting, decimal>(SkinConfiguration.LegacySetting.Version)?.Value) > 1M;

            frameSprite.Texture = skin.GetStableTexture(@"ranking-graph") ?? classicFallback?.GetStableTexture(@"ranking-graph");
            graphContainer.Position = new Vector2(useNewLayout ? 5 : 10) * LegacySkin.STABLE_MAGIC_SCALE_FACTOR;
        }

        protected override void Dispose(bool isDisposing)
        {
            base.Dispose(isDisposing);

            if (skin.IsNotNull())
                skin.SourceChanged -= onSkinChanged;
        }

        private void updateState()
        {
            if (score.Value is IScoreWithReplayData hasReplayData)
            {
                var graph = getDownsampledGraph(hasReplayData);

                graphContainer.Alpha = graph.Count > 0 ? 1 : 0;
                passingPath.Vertices = failingPath.Vertices = graph;

                updateTooltipText(hasReplayData);
            }
            else
            {
                graphContainer.Alpha = 0;
                TooltipText = default;
            }
        }

        private List<Vector2> getDownsampledGraph(IScoreWithReplayData scoreWithReplayData)
        {
            var hpGraph = scoreWithReplayData.HealthGraph;

            if (hpGraph.Count >= 2)
            {
                double startTime = hpGraph[0].Time;
                double endTime = hpGraph[^1].Time;
                double timeRange = endTime - startTime;

                if (timeRange <= 0)
                    return [];

                int stride = 1;
                while (hpGraph.Count / stride > 100)
                    stride *= 2;

                var result = new List<Vector2>(hpGraph.Count / stride);

                for (int i = 0; i < hpGraph.Count; i += stride)
                {
                    var point = hpGraph[i];
                    double x = Math.Clamp((point.Time - startTime) / timeRange, 0, 1);
                    double y = 1 - Math.Clamp(point.Health, 0, 1);
                    result.Add(new Vector2((float)x, (float)y) * pathSize);
                }

                return result;
            }

            var basics = scoreWithReplayData.HitEvents.Where(e => e.Result.IsBasic()).OrderBy(e => e.HitObject.StartTime).ToList();
            if (basics.Count < 2)
                return [];

            double hitStart = basics[0].HitObject.StartTime;
            double hitEnd = basics[^1].HitObject.StartTime;
            double hitRange = hitEnd - hitStart;

            if (hitRange <= 0)
                return [];

            var fallbackResult = new List<Vector2>(basics.Count);
            double hp = 0.85;

            foreach (var hit in basics)
            {
                hp = Math.Clamp(hp + hitResultHealthDelta(hit.Result), 0, 1);
                double x = Math.Clamp((hit.HitObject.StartTime - hitStart) / hitRange, 0, 1);
                fallbackResult.Add(new Vector2((float)x, (float)(1 - hp)) * pathSize);
            }

            return fallbackResult;
        }

        private static double hitResultHealthDelta(HitResult result)
        {
            switch (result)
            {
                case HitResult.Perfect:
                case HitResult.Great:
                    return 0.012;

                case HitResult.Good:
                    return 0.008;

                case HitResult.Ok:
                    return 0.005;

                case HitResult.Meh:
                    return 0.002;

                default:
                    return result.IsHit() ? 0.008 : -0.2;
            }
        }

        /// <seealso href="https://github.com/peppy/osu-stable-reference/blob/6b3838c41c4b8005cadf7db0b503ae967776d9f9/osu!/GameModes/Ranking/Ranking.cs#L416-L428"/>
        /// <remarks>
        /// Spinning statistics (see https://github.com/peppy/osu-stable-reference/blob/6b3838c41c4b8005cadf7db0b503ae967776d9f9/osu!/GameModes/Ranking/Ranking.cs#L430-L437)
        /// currently not implemented.
        /// </remarks>
        private void updateTooltipText(IScoreWithReplayData hasReplayData)
        {
            if (hasReplayData.HitEvents.Count == 0)
            {
                TooltipText = default;
                return;
            }

            double earlySum = 0, lateSum = 0;
            int earlyCount = 0, lateCount = 0;

            foreach (var hitEvent in hasReplayData.HitEvents)
            {
                if (!hitEvent.Result.IsBasic() || !hitEvent.Result.IsHit())
                    continue;

                if (hitEvent.TimeOffset >= 0)
                {
                    lateSum += hitEvent.TimeOffset;
                    lateCount++;
                }
                else
                {
                    earlySum += hitEvent.TimeOffset;
                    earlyCount++;
                }
            }

            double earlyAverage = earlyCount > 0 ? earlySum / earlyCount : 0;
            double lateAverage = lateCount > 0 ? lateSum / lateCount : 0;

            var unstableRate = hasReplayData.HitEvents.CalculateUnstableRate();
            TooltipText = ResultsScreenStrings.LegacyHealthGraphTooltipText(earlyAverage, lateAverage, unstableRate?.Result ?? 0);
        }

        #region ISerialisableDrawable

        public bool UsesFixedAnchor { get; set; }

        #endregion

        #region IAnimatableSkinnable

        [SettingSource(typeof(SkinnableComponentStrings), nameof(SkinnableComponentStrings.ScreenAnimationGroup), nameof(SkinnableComponentStrings.ScreenAnimationGroupDescription))]
        public BindableInt GroupNumber { get; } = new BindableInt
        {
            MinValue = 0,
            MaxValue = 10,
        };

        int IAnimatableSkinnable.GroupNumber => GroupNumber.Value;

        public double StartAnimating(double startTime)
        {
            FinishAnimating();

            // https://github.com/peppy/osu-stable-reference/blob/6b3838c41c4b8005cadf7db0b503ae967776d9f9/osu!/GameModes/Ranking/Ranking.cs#L467
            const double graph_reveal_duration = 4000;

            passingContainer.Width = 0;
            failingContainer.Width = 0;

            using (BeginAbsoluteSequence(startTime))
            {
                passingContainer.ResizeWidthTo(1, graph_reveal_duration);
                failingContainer.ResizeWidthTo(1, graph_reveal_duration);
            }

            // do not delay any further animations in the sequence with this element's animation
            return startTime;
        }

        public void FinishAnimating()
        {
            passingContainer.FinishTransforms();
            failingContainer.FinishTransforms();
        }

        #endregion
    }
}
