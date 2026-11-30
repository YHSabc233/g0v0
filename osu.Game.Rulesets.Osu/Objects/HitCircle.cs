// Copyright (c) ppy Pty Ltd <contact@ppy.sh> & GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE & LICENCE-OSU file in the repository root for full licence text.

using System;
using osu.Game.Rulesets.Judgements;
using osu.Game.Rulesets.Objects.Legacy;
using osu.Game.Rulesets.Osu.Judgements;

namespace osu.Game.Rulesets.Osu.Objects
{
    public class HitCircle : OsuHitObject, IHasLegacyHoldEndTime
    {
        /// <summary>
        /// The end time of the legacy "Hold" object this circle was converted from, if any.
        /// </summary>
        public double? LegacyHoldEndTime { get; set; }

        double IHasLegacyHoldEndTime.LegacyEndTime => LegacyHoldEndTime ?? double.NaN;

        internal static int TruncateLegacyTime(double time) => unchecked((int)(long)Math.Clamp(Math.Truncate(time), -4e18, 4e18));

        public override Judgement CreateJudgement() => new OsuJudgement();
    }
}
