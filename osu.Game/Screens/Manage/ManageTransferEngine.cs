// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace osu.Game.Screens.Manage
{
    /// <summary>
    /// Whether entries are duplicated into the destination installation or removed from the source afterwards.
    /// </summary>
    public enum ManageTransferMode
    {
        Copy,
        Move,
    }

    /// <summary>
    /// Writes a batch of entries into an installation, and removes them from the source when moving.
    /// </summary>
    public static class ManageTransferEngine
    {
        /// <summary>
        /// Performs a transfer of entries which all belong to the same content category.
        /// </summary>
        public static async Task<ManageWriteResult> ExecuteAsync(ManageInstance source, ManageInstance target, IReadOnlyList<ManageTransferItem> items,
                                                                 ManageTransferMode mode, IProgress<float>? progress, CancellationToken cancellationToken)
        {
            if (items.Count == 0)
            {
                progress?.Report(1);
                return new ManageWriteResult();
            }

            if (mode == ManageTransferMode.Move && items[0].Content != ManageContentType.Replays)
                throw new NotSupportedException(@"This category cannot be moved safely.");

            ManageWriteResult result = await target.WriteAsync(items, progress, cancellationToken).ConfigureAwait(false);

            if (mode == ManageTransferMode.Move && result.WrittenKeys.Count > 0)
                await source.DeleteAsync(items[0].Content, result.WrittenKeys, cancellationToken).ConfigureAwait(false);

            return result;
        }
    }
}
