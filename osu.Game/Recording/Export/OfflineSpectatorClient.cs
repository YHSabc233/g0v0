// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Threading.Tasks;
using osu.Framework.Bindables;
using osu.Game.Online.Spectator;

namespace osu.Game.Recording.Export
{
    /// <summary>
    /// Disconnected spectator service for a private export scene. Never loaded or connected.
    /// </summary>
    internal partial class OfflineSpectatorClient : SpectatorClient
    {
        public override IBindable<bool> IsConnected { get; } = new BindableBool();

        protected override Task<bool> BeginPlayingInternal(long? scoreToken, SpectatorState state) => Task.FromResult(false);

        protected override Task SendFramesInternal(long? scoreToken, FrameDataBundle bundle) => unsupported();

        protected override Task EndPlayingInternal(long? scoreToken, SpectatedUserState finalState) => Task.CompletedTask;

        protected override Task WatchUserInternal(int userId) => unsupported();

        protected override Task StopWatchingUserInternal(int userId) => Task.CompletedTask;

        protected override Task DisconnectInternal() => Task.CompletedTask;

        public override Task Reconnect() => unsupported();

        private static Task unsupported() => Task.FromException(new NotSupportedException(@"Offline export has no spectator connection."));
    }
}
