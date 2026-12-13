// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;

namespace osu.Game.Screens.Manage
{
    /// <summary>
    /// An entry which could not be written into the destination installation.
    /// </summary>
    public class ManageWriteFailure
    {
        public string Name { get; }

        public string Reason { get; }

        public ManageWriteFailure(string name, string reason)
        {
            Name = name;
            Reason = reason;
        }
    }

    /// <summary>
    /// The outcome of writing entries into an installation.
    /// </summary>
    public class ManageWriteResult
    {
        /// <summary>
        /// The keys of the entries which were written (or already present in an equivalent form).
        /// </summary>
        public List<string> WrittenKeys { get; } = new List<string>();

        /// <summary>
        /// The keys of the entries which were already present in the destination and therefore left alone.
        /// </summary>
        public List<string> SkippedKeys { get; } = new List<string>();

        public List<string> ConflictKeys { get; } = new List<string>();

        public List<ManageWriteFailure> Failures { get; } = new List<ManageWriteFailure>();

        public int Written => WrittenKeys.Count;

        public int Skipped => SkippedKeys.Count;
    }
}
