// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using NUnit.Framework;
using osu.Game.Rulesets.Objects;
using osu.Game.Rulesets.Objects.Legacy;
using osu.Game.Rulesets.Osu.Objects.Drawables;
using osuTK;

namespace osu.Game.Rulesets.Osu.Tests
{
    [TestFixture]
    public class LegacySliderBallPathTest
    {
        [Test]
        public void TestVersion9BezierWithFewControlPoints()
        {
            var edges = new List<LegacySliderBallPath.Edge>();

            Assert.That(LegacySliderBallPath.Build(createPath(4), Vector2.Zero, edges), Is.True);
            Assert.That(edges, Is.Not.Empty);
        }

        [Test]
        public void TestVersion9BezierWithManyControlPointsDoesNotStall()
        {
            var edges = new List<LegacySliderBallPath.Edge>();
            var stopwatch = Stopwatch.StartNew();

            // a single bezier segment this long would take on the order of 10^11 operations to sample like stable does.
            LegacySliderBallPath.Build(createPath(2000), Vector2.Zero, edges);

            Assert.That(stopwatch.Elapsed.TotalSeconds, Is.LessThan(5));
        }

        private static SliderPath createPath(int controlPoints)
        {
            string pointString = "B|" + string.Join('|', Enumerable.Range(1, controlPoints).Select(i => $"{i % 50 * 10}:{i / 50 * 10}"));

            return new SliderPath
            {
                LegacyPath = new LegacySliderPath(pointString, Vector2.Zero, 9),
            };
        }
    }
}
