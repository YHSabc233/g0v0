// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Threading.Tasks;

namespace osu.Game.Screens.Manage
{
    /// <summary>
    /// The operations a row can trigger on the entries it displays.
    /// </summary>
    public interface IManageEntryActions
    {
        Task DeleteAsync(ManageContentType content, string key, string displayName);

        Task ExportAsync(ManageContentType content, string key);

        Task SetDifficultyHiddenAsync(ManageBeatmapSetEntry set, ManageDifficultyEntry difficulty, bool hidden);

        Task SetRulesetEnabledAsync(ManageRulesetEntry ruleset, bool enabled);

        Task EditSettingAsync(ManageSettingEntry setting);

        Task RemoveFromCollectionAsync(ManageCollectionEntry collection, string hash);
    }
}
