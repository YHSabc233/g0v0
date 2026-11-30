// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using osu.Framework.Bindables;
using osu.Game.Online.API;
using osu.Game.Online.Matchmaking;
using osu.Game.Online.Matchmaking.Requests;
using osu.Game.Online.Matchmaking.Responses;
using osu.Game.Online.Multiplayer;
using osu.Game.Online.Multiplayer.MatchTypes.RankedPlay;
using osu.Game.Online.Rooms;

namespace osu.Game.Recording.Export
{
    /// <summary>
    /// Disconnected multiplayer service for a private export scene. Never loaded or connected.
    /// </summary>
    internal partial class OfflineMultiplayerClient : MultiplayerClient
    {
        public override IBindable<bool> IsConnected { get; } = new BindableBool();

        protected override Task<MultiplayerRoom> CreateRoomInternal(MultiplayerRoom room) => Task.FromException<MultiplayerRoom>(new NotSupportedException(@"Offline export has no multiplayer connection."));

        protected override Task<MultiplayerRoom> JoinRoomInternal(long roomId, string? password = null) => Task.FromException<MultiplayerRoom>(new NotSupportedException(@"Offline export has no multiplayer connection."));

        protected override Task LeaveRoomInternal() => unsupported();

        public override Task InvitePlayer(int userId) => unsupported();

        public override Task TransferHost(int userId) => unsupported();

        public override Task KickUser(int userId) => unsupported();

        public override Task ChangeSettings(MultiplayerRoomSettings settings) => unsupported();

        public override Task ChangeState(MultiplayerUserState newState) => unsupported();

        public override Task ChangeBeatmapAvailability(BeatmapAvailability newBeatmapAvailability) => unsupported();

        public override Task ChangeUserStyle(int? beatmapId, int? rulesetId) => unsupported();

        public override Task ChangeUserMods(IEnumerable<APIMod> newMods) => unsupported();

        public override Task SendMatchRequest(MatchUserRequest request) => unsupported();

        public override Task StartMatch() => unsupported();

        public override Task AbortGameplay() => unsupported();

        public override Task AbortMatch() => unsupported();

        public override Task AddPlaylistItem(MultiplayerPlaylistItem item) => unsupported();

        public override Task EditPlaylistItem(MultiplayerPlaylistItem item) => unsupported();

        public override Task RemovePlaylistItem(long playlistItemId) => unsupported();

        public override Task VoteToSkipIntro() => unsupported();

        public override Task DiscardCards(RankedPlayCardItem[] cards) => unsupported();

        public override Task PlayCard(RankedPlayCardItem card) => unsupported();

        public override Task<MatchmakingPool[]> GetMatchmakingPoolsOfType(MatchmakingPoolType type) => Task.FromException<MatchmakingPool[]>(new NotSupportedException(@"Offline export has no multiplayer connection."));

        public override Task<MatchmakingJoinLobbyResponse> MatchmakingJoinLobbyWithParams(MatchmakingJoinLobbyRequest request) => Task.FromException<MatchmakingJoinLobbyResponse>(new NotSupportedException(@"Offline export has no multiplayer connection."));

        public override Task MatchmakingLeaveLobby() => unsupported();

        public override Task MatchmakingJoinQueue(int poolId) => unsupported();

        public override Task MatchmakingLeaveQueue() => unsupported();

        public override Task MatchmakingAcceptInvitation() => unsupported();

        public override Task<MatchmakingIssueDuelResponse> MatchmakingIssueDuel(MatchmakingIssueDuelRequest request) => Task.FromException<MatchmakingIssueDuelResponse>(new NotSupportedException(@"Offline export has no multiplayer connection."));

        public override Task<MatchmakingAcceptDuelResponse> MatchmakingAcceptDuel(MatchmakingAcceptDuelRequest request) => Task.FromException<MatchmakingAcceptDuelResponse>(new NotSupportedException(@"Offline export has no multiplayer connection."));

        public override Task MatchmakingDeclineInvitation() => unsupported();

        public override Task MatchmakingToggleSelection(long playlistItemId) => unsupported();

        public override Task MatchmakingSkipToNextStage() => unsupported();

        protected override Task DisconnectInternal() => Task.CompletedTask;

        public override Task Reconnect() => unsupported();

        private static Task unsupported() => Task.FromException(new NotSupportedException(@"Offline export has no multiplayer connection."));
    }
}
