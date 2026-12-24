// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.IO;
using osu.Framework.Extensions;
using osu.Framework.Logging;

namespace osu.Game.Rulesets
{
    public class RulesetHashCache
    {
        public readonly Dictionary<string, string> RulesetsHashes = new Dictionary<string, string>();

        public RulesetHashCache(RulesetStore store)
        {
            foreach (var rulesetInfo in store.AvailableRulesets)
            {
                if (rulesetInfo.OnlineID >= 0 && rulesetInfo.OnlineID <= 3)
                    continue;

                try
                {
                    Ruleset instance = rulesetInfo.CreateInstance();
                    string location = instance.GetType().Assembly.Location;

                    // assemblies loaded from memory or bundled into a single-file host have no location on disk.
                    if (string.IsNullOrEmpty(location))
                        continue;

                    using var str = File.OpenRead(location);
                    RulesetsHashes[instance.ShortName] = str.ComputeSHA2Hash();
                }
                catch (Exception e)
                {
                    // a single unreadable ruleset assembly should not prevent the game from starting.
                    Logger.Error(e, $"Failed to compute the hash of ruleset {rulesetInfo.ShortName}.");
                }
            }
        }

        public string? GetHash(string shortName)
        {
            RulesetsHashes.TryGetValue(shortName, out string? hash);
            return hash;
        }

        public string? GetHash(RulesetInfo rulesetInfo) => GetHash(rulesetInfo.ShortName);

        public string? GetHash(Ruleset ruleset) => GetHash(ruleset.ShortName);
    }
}
