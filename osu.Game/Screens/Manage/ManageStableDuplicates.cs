// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;

namespace osu.Game.Screens.Manage
{
    internal sealed class ManageStableDuplicates
    {
        public enum Match
        {
            New,
            Existing,
            Conflict,
        }

        private readonly HashSet<string> beatmapHashes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<int> beatmapIds = new HashSet<int>();
        private readonly HashSet<string> skinFingerprints = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> skinNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public void Add(ManageBeatmapSetEntry set)
        {
            beatmapHashes.UnionWith(set.Difficulties.Select(d => d.MD5Hash).Where(h => h.Length > 0));

            if (set.OnlineID > 0)
                beatmapIds.Add(set.OnlineID);
        }

        public void Add(string name, string? fingerprint)
        {
            skinNames.Add(name.Trim());

            if (fingerprint != null)
                skinFingerprints.Add(fingerprint);
        }

        public Match Compare(ManageBeatmapSetEntry set)
        {
            int matched = set.Difficulties.Count(d => beatmapHashes.Contains(d.MD5Hash));

            if (matched > 0 && matched == set.Difficulties.Count)
                return Match.Existing;

            return matched > 0 || beatmapIds.Contains(set.OnlineID) ? Match.Conflict : Match.New;
        }

        public Match Compare(string name, string? fingerprint)
        {
            if (fingerprint != null && skinFingerprints.Contains(fingerprint))
                return Match.Existing;

            return skinNames.Contains(name.Trim()) ? Match.Conflict : Match.New;
        }

        public static string? Fingerprint(IReadOnlyCollection<ManageFile> files, CancellationToken cancellationToken)
        {
            if (files.Count == 0)
                return null;

            var parts = new List<string>(files.Count);

            foreach (ManageFile file in files)
            {
                cancellationToken.ThrowIfCancellationRequested();
                using var stream = file.Open();
                parts.Add($@"{Convert.ToHexString(SHA256.HashData(stream))}:{file.Filename.Replace('\\', '/').ToUpperInvariant()}");
            }

            parts.Sort(StringComparer.Ordinal);
            return string.Concat(parts.Select(part => $@"{part.Length}:{part}"));
        }
    }
}
