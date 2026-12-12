// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;

namespace osu.Game.Screens.Manage
{
    /// <summary>
    /// Shared helpers for the searchable entry lists shown by the manage screen.
    /// </summary>
    public static class ManageEntry
    {
        /// <summary>
        /// Whether all of the supplied search terms appear in <paramref name="searchText"/>.
        /// </summary>
        public static bool Matches(string searchText, IEnumerable<string> terms)
        {
            foreach (string term in terms)
            {
                if (searchText.IndexOf(term, StringComparison.OrdinalIgnoreCase) < 0)
                    return false;
            }

            return true;
        }

        /// <summary>
        /// Combines the searchable fields of an entry into a single haystack.
        /// </summary>
        public static string JoinSearchText(params string?[] parts) => string.Join(' ', parts.Where(p => !string.IsNullOrWhiteSpace(p)));
    }
}
