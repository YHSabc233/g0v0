// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using System.Linq;
using osu.Game.Beatmaps;
using osu.Game.Rulesets.Objects;
using osu.Game.Rulesets.Objects.Legacy;
using osu.Game.Rulesets.Objects.Types;

namespace osu.Game.Rulesets.Osu.Objects.Drawables
{
    internal sealed class LegacySliderBodyDrawState
    {
        private readonly int[] starts;
        private readonly int[] ends;
        private int? previousClock;
        private int previousPreempt;
        private int first, last;

        internal LegacySliderBodyDrawState(int[] starts, int[] ends)
        {
            this.starts = starts;
            this.ends = ends;
        }

        internal int EndTimeAt(int index) => ends[index];

        internal bool CanDraw(int index, int clock, int preempt)
        {
            if (previousClock != clock || previousPreempt != preempt)
            {
                int minimalLeft = unchecked(clock - preempt);
                int minimalRight = unchecked(clock + preempt);
                int lo = 0, hi = ends.Length - 1;

                // List<HitObject>.BinarySearch(HitObjectDummy), including its unspecified
                // result on this incorrectly ordered key. Do not replace with a lower bound.
                while (lo <= hi)
                {
                    int mid = lo + ((hi - lo) >> 1);
                    int comparison = ends[mid].CompareTo(minimalLeft);

                    if (comparison == 0)
                    {
                        lo = mid;
                        break;
                    }

                    if (comparison < 0) lo = mid + 1;
                    else hi = mid - 1;
                }

                first = lo;
                last = first;

                while (last < starts.Length - 1 && starts[last] <= minimalRight)
                    last++;

                previousClock = clock;
                previousPreempt = preempt;
            }

            return index >= first && index <= last && index < starts.Length;
        }

        internal static void Apply(IBeatmap beatmap)
        {
            var objects = beatmap.HitObjects.OfType<OsuHitObject>().ToList();
            int[] starts = new int[objects.Count];
            int[] ends = new int[objects.Count];
            var edges = new List<LegacySliderBallPath.Edge>();
            bool unordered = false;

            for (int i = 0; i < objects.Count; i++)
            {
                OsuHitObject obj = objects[i];
                starts[i] = legacyInteger(obj.StartTime);
                ends[i] = obj is HitCircle { LegacyHoldEndTime: double holdEnd } ? legacyInteger(holdEnd) : legacyInteger(obj.GetEndTime());
                if (obj is Spinner { LegacyEndTime: double spinnerEnd })
                    ends[i] = legacyInteger(spinnerEnd);

                if (obj is Slider slider && slider.Path.LegacyPath != null)
                {
                    bool hasPath = LegacySliderBallPath.Build(slider.Path, slider.Position, edges);

                    if (!hasPath && edges.Count == 0)
                        ends[i] = starts[i];

                    var timingPoint = beatmap.ControlPointInfo.TimingPointAt(slider.StartTime);
                    double beatLength = timingPoint.LegacyBeatLength ?? timingPoint.BeatLength;
                    double scoringDistance = 100.0 * beatmap.Difficulty.SliderMultiplier / beatmap.Difficulty.SliderTickRate;
                    // converting lazer's field-units-per-ms velocity back to per-second units.
                    double speed = scoringDistance * beatmap.Difficulty.SliderTickRate;

                    if (beatLength > 0)
                        speed *= 1000.0 / LegacyRulesetExtensions.GetPrecisionAdjustedBeatLength(slider, timingPoint, OsuRuleset.SHORT_NAME);

                    // Match SliderOsu.UpdateCalculations: cumulative differences are floats,
                    // and time is accumulated in path order for each forward/reverse span.
                    if (hasPath && speed > 0 && double.IsFinite(speed) && (long)edges.Count * slider.SpanCount() <= 2000000)
                    {
                        double[] durations = new double[edges.Count];
                        double length = 0;

                        for (int j = 0; j < edges.Count; j++)
                        {
                            double previous = length;
                            length += (edges[j].To - edges[j].From).Length;
                            durations[j] = 1000.0 * (float)(length - previous) / speed;
                        }

                        double time = starts[i];

                        for (int span = 0; span < slider.SpanCount(); span++)
                        {
                            for (int j = 0; j < durations.Length; j++)
                                time += durations[span % 2 == 0 ? j : durations.Length - 1 - j];
                        }

                        ends[i] = legacyInteger(time);
                    }
                }

                unordered |= i > 0 && ends[i] < ends[i - 1];
            }

            // Ordinary ordered maps need no additional drawable state.
            var state = unordered ? new LegacySliderBodyDrawState(starts, ends) : null;

            // for when such spinners should not interrupt slider bodies.
            var stateIgnoringNegativeSpinners = state;
            int[]? adjustedEnds = null;

            for (int i = 0; i < objects.Count; i++)
            {
                if (objects[i] is Spinner { LegacyEndTime: double spinnerEnd } spinner && spinnerEnd < spinner.StartTime)
                {
                    adjustedEnds ??= (int[])ends.Clone();
                    adjustedEnds[i] = starts[i];
                }
            }

            if (adjustedEnds != null)
            {
                bool adjustedUnordered = false;

                for (int i = 1; i < adjustedEnds.Length && !adjustedUnordered; i++)
                    adjustedUnordered = adjustedEnds[i] < adjustedEnds[i - 1];

                stateIgnoringNegativeSpinners = adjustedUnordered ? new LegacySliderBodyDrawState(starts, adjustedEnds) : null;
            }

            for (int i = 0; i < objects.Count; i++)
            {
                if (objects[i] is not Slider slider)
                    continue;

                bool legacyPath = slider.Path.LegacyPath != null;
                slider.LegacyBodyDrawState = legacyPath ? state : null;
                slider.LegacyBodyDrawStateIgnoringNegativeSpinners = legacyPath ? stateIgnoringNegativeSpinners : null;
                slider.LegacyBodyDrawIndex = i;
            }
        }

        private static int legacyInteger(double value)
            => !double.IsFinite(value) || value < int.MinValue || value > int.MaxValue ? int.MinValue : (int)value;
    }
}
