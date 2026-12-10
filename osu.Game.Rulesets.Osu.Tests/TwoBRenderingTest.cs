// Copyright (c) ppy Pty Ltd <contact@ppy.sh> & GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE & LICENCE-OSU file in the repository root for full licence text.

using System;
using NUnit.Framework;
using osu.Game.Beatmaps;
using osu.Game.Rulesets.Objects;
using osu.Game.Rulesets.Objects.Types;
using osu.Game.Rulesets.Osu.Objects;

namespace osu.Game.Rulesets.Osu.Tests
{
    [TestFixture]
    public class TwoBRenderingTest
    {
        [Test]
        public void TestStandardStackOrdering()
        {
            var c1 = new HitCircle { StartTime = 1000 };
            var c2 = new HitCircle { StartTime = 1200 };
            var c3 = new HitCircle { StartTime = 1400 };

            var beatmap = new Beatmap<OsuHitObject>
            {
                HitObjects = { c1, c2, c3 }
            };

            var order = computeDrawOrder(beatmap);
            Assert.That(order[c1], Is.GreaterThan(order[c2]));
            Assert.That(order[c2], Is.GreaterThan(order[c3]));
        }

        [Test]
        public void TestInnerSliderInsideOuterSlider()
        {
            // Inner slider must be on top of outer slider.
            var outerSlider = createSlider(4000, 2000);
            var innerSlider = createSlider(4375, 500);

            var beatmap = new Beatmap<OsuHitObject>
            {
                HitObjects = { outerSlider, innerSlider }
            };

            var order = computeDrawOrder(beatmap);
            Assert.That(order[innerSlider], Is.GreaterThan(order[outerSlider]));
        }

        [Test]
        public void TestCircleInsideSlider()
        {
            // Circle must be on top of outer slider.
            var slider = createSlider(4000, 2000);
            var circle = new HitCircle { StartTime = 4375 };

            var beatmap = new Beatmap<OsuHitObject>
            {
                HitObjects = { slider, circle }
            };

            var order = computeDrawOrder(beatmap);
            Assert.That(order[circle], Is.GreaterThan(order[slider]));
        }

        [Test]
        public void TestSimultaneousObjectsFileOrder()
        {
            // When two objects start at the exact same time, the later one in the file is on top.
            var objA = new HitCircle { StartTime = 4000 };
            var objB = new HitCircle { StartTime = 4000 };

            // AB order
            var beatmapAb = new Beatmap<OsuHitObject>
            {
                HitObjects = { objA, objB }
            };
            var orderAb = computeDrawOrder(beatmapAb);
            Assert.That(orderAb[objB], Is.GreaterThan(orderAb[objA]));

            // BA order
            var beatmapBa = new Beatmap<OsuHitObject>
            {
                HitObjects = { objB, objA }
            };
            var orderBa = computeDrawOrder(beatmapBa);
            Assert.That(orderBa[objA], Is.GreaterThan(orderBa[objB]));
        }

        [Test]
        public void TestSimultaneousCircleAndSlider()
        {
            var circle = new HitCircle { StartTime = 10000 };
            var slider = createSlider(10000, 500);

            // Circle then Slider
            var beatmap1 = new Beatmap<OsuHitObject>
            {
                HitObjects = { circle, slider }
            };
            var order1 = computeDrawOrder(beatmap1);
            Assert.That(order1[slider], Is.GreaterThan(order1[circle]));

            // Slider then Circle
            var beatmap2 = new Beatmap<OsuHitObject>
            {
                HitObjects = { slider, circle }
            };
            var order2 = computeDrawOrder(beatmap2);
            Assert.That(order2[circle], Is.GreaterThan(order2[slider]));
        }

        private Slider createSlider(double startTime, double duration)
        {
            var slider = new Slider
            {
                StartTime = startTime,
                Path = new SliderPath(PathType.LINEAR, new[]
                {
                    osuTK.Vector2.Zero,
                    new osuTK.Vector2(100, 0)
                }, 100)
            };
            return slider;
        }

        private System.Collections.Generic.Dictionary<HitObject, int> computeDrawOrder(IBeatmap beatmap)
        {
            var drawOrderMap = new System.Collections.Generic.Dictionary<HitObject, int>();
            var rawObjects = beatmap.HitObjects;
            var indexed = new (HitObject obj, int index)[rawObjects.Count];
            for (int i = 0; i < rawObjects.Count; i++)
                indexed[i] = (rawObjects[i], i);

            Array.Sort(indexed, (a, b) =>
            {
                if (a.index == b.index) return 0;

                if (a.index < b.index)
                {
                    bool bOnTop = b.obj.StartTime <= a.obj.GetEndTime();
                    return bOnTop ? -1 : 1;
                }
                else
                {
                    bool aOnTop = a.obj.StartTime <= b.obj.GetEndTime();
                    return aOnTop ? 1 : -1;
                }
            });

            for (int i = 0; i < indexed.Length; i++)
                drawOrderMap[indexed[i].obj] = i;

            return drawOrderMap;
        }
    }
}
