// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Platform;
using osu.Game.Database;
using Realms;

namespace osu.Game.Recording.Export
{
    /// <summary>
    /// Private model storage whose consumers use fixed snapshots instead of update-thread notifications.
    /// </summary>
    internal sealed class OfflineRealmAccess : RealmAccess
    {
        public OfflineRealmAccess(Storage storage)
            : base(storage, @"export")
        {
        }

        public override IDisposable RegisterForNotifications<T>(Func<Realm, IQueryable<T>> query, NotificationCallbackDelegate<T> callback)
            => new InvokeOnDisposal(() => { });
    }
}
