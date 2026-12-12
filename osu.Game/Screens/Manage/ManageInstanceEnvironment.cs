// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Game.Database;

namespace osu.Game.Screens.Manage
{
    /// <summary>
    /// What the running client knows about its own installation, so that the manage screen can tell it apart from the others.
    /// </summary>
    /// <remarks>
    /// The installation the running client uses is special: its database is already opened by <see cref="RealmAccess"/>,
    /// which means it cannot be reached through a second connection at all.
    /// </remarks>
    public readonly struct ManageInstanceEnvironment
    {
        /// <summary>
        /// The data directory of the running client, or <see langword="null"/> when it is unknown.
        /// </summary>
        public string? RunningPath { get; init; }

        /// <summary>
        /// The realm access which owns the database of the running client.
        /// </summary>
        public RealmAccess? RunningRealm { get; init; }

        /// <summary>
        /// Whether <paramref name="path"/> is the data directory of the running client.
        /// </summary>
        public bool IsRunningInstallation(string? path) => RunningPath != null && ManageInstance.IsSameDirectory(RunningPath, path);

        /// <summary>
        /// Whether the given directory is the installation of the running client, and can be displayed as such.
        /// </summary>
        public bool Owns(string? path) => RunningRealm != null && IsRunningInstallation(path);

        /// <summary>
        /// The installation of the running client, when <paramref name="path"/> points at it.
        /// </summary>
        /// <remarks>
        /// Returns <see langword="null"/> when the running client's database is not reachable, in which case the directory is
        /// better treated as any other one.
        /// </remarks>
        public ManageInstance? CreateRunning(string path) => Owns(path) ? new LazerManageInstance(path, RunningRealm!) : null;

        /// <summary>
        /// Whether the installation of the running client can be displayed at all.
        /// </summary>
        public bool CanOpenRunning => RunningPath != null && RunningRealm != null;
    }
}
