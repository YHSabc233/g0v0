// Copyright (c) ppy Pty Ltd <contact@ppy.sh> & GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE & LICENCE-OSU file in the repository root for full licence text.

namespace osu.Game.Online.Leaderboards
{
    public enum LeaderboardState
    {
        Success,
        Retrieving,
        NoScores,

        NetworkFailure = LeaderboardFailState.NetworkFailure,
        BeatmapUnavailable = LeaderboardFailState.BeatmapUnavailable,
        RulesetUnavailable = LeaderboardFailState.RulesetUnavailable,
        NoneSelected = LeaderboardFailState.NoneSelected,
        NotLoggedIn = LeaderboardFailState.NotLoggedIn,
        NoTeam = LeaderboardFailState.NoTeam,
    }
}
