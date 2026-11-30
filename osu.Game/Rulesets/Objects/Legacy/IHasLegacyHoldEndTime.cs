// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

namespace osu.Game.Rulesets.Objects.Legacy
{
    /// <summary>
    /// A legacy "Hold" hit object which retains the end time written in the beatmap file.
    /// </summary>
    public interface IHasLegacyHoldEndTime
    {
        double LegacyEndTime { get; }
    }
}
