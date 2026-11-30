// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osuTK;

namespace osu.Game.Rulesets.Objects.Legacy
{
    public sealed record LegacySliderPath(string PointString, Vector2 Origin, int FormatVersion, double? RawExpectedDistance = null);
}
