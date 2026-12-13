// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Localisation;

namespace osu.Game.Localisation
{
    public static class ManageScreenStrings
    {
        private const string prefix = @"osu.Game.Resources.Localisation.ManageScreen";

        /// <summary>
        /// "Manage &amp; sync"
        /// </summary>
        public static LocalisableString Title => new TranslatableString(getKey(@"title"), @"Manage & sync");

        /// <summary>
        /// "Caution: experimental feature"
        /// </summary>
        public static LocalisableString DisclaimerHeader => new TranslatableString(getKey(@"disclaimer_header"), @"Caution: experimental feature");

        /// <summary>
        /// "This tool is experimental. Back up your game data as needed before making any changes.
        /// Most operations here are permanent; do not use them if you are not sure what they do.
        /// Any data loss caused by doing so is your own responsibility."
        /// </summary>
        public static LocalisableString DisclaimerBody => new TranslatableString(getKey(@"disclaimer_body"), @"This tool is experimental. Back up your game data as needed before making any changes.
Most operations here are permanent; do not use them if you are not sure what they do.
Any data loss caused by doing so is your own responsibility.");

        /// <summary>
        /// "I understand, continue"
        /// </summary>
        public static LocalisableString DisclaimerContinue => new TranslatableString(getKey(@"disclaimer_continue"), @"I understand, continue");

        /// <summary>
        /// "This action is not available for this item."
        /// </summary>
        public static LocalisableString ActionUnavailable => new TranslatableString(getKey(@"action_unavailable"), @"This action is not available for this item.");

        /// <summary>
        /// "g0v0!"
        /// </summary>
        public static LocalisableString WordmarkPrefix => new TranslatableString(getKey(@"wordmark_prefix"), @"g0v0!");

        /// <summary>
        /// "manage"
        /// </summary>
        public static LocalisableString WordmarkSuffix => new TranslatableString(getKey(@"wordmark_suffix"), @"manage");

        /// <summary>
        /// "Select an installation to display here"
        /// </summary>
        public static LocalisableString EmptyStateDescription => new TranslatableString(getKey(@"empty_state_description"), @"Select an installation to display here");

        /// <summary>
        /// "Select installation"
        /// </summary>
        public static LocalisableString SelectInstance => new TranslatableString(getKey(@"select_instance"), @"Select installation");

        /// <summary>
        /// "Open current installation"
        /// </summary>
        public static LocalisableString OpenCurrentInstance => new TranslatableString(getKey(@"open_current_instance"), @"Open current installation");

        /// <summary>
        /// "osu!stable"
        /// </summary>
        public static LocalisableString InstanceStable => new TranslatableString(getKey(@"instance_stable"), @"osu!stable");

        /// <summary>
        /// "lazer"
        /// </summary>
        public static LocalisableString InstanceLazer => new TranslatableString(getKey(@"instance_lazer"), @"lazer");

        /// <summary>
        /// "{0} (current)"
        /// </summary>
        public static LocalisableString InstanceRunning(string kind) => new TranslatableString(getKey(@"instance_running"), @"{0} (current)", kind);

        /// <summary>
        /// "The selected directory no longer exists."
        /// </summary>
        public static LocalisableString DirectoryMissing => new TranslatableString(getKey(@"directory_missing"), @"The selected directory no longer exists.");

        /// <summary>
        /// "The selected directory is not a stable or lazer installation."
        /// </summary>
        public static LocalisableString DirectoryNotInstallation => new TranslatableString(getKey(@"directory_not_installation"), @"The selected directory is not a stable or lazer installation.");

        /// <summary>
        /// "This installation is in use by another running client."
        /// </summary>
        public static LocalisableString DirectoryInUse => new TranslatableString(getKey(@"directory_in_use"), @"This installation is in use by another running client.");

        /// <summary>
        /// "This installation is already displayed on the other side."
        /// </summary>
        public static LocalisableString InstanceAlreadyOpen => new TranslatableString(getKey(@"instance_already_open"), @"This installation is already displayed on the other side.");

        /// <summary>
        /// "Refresh"
        /// </summary>
        public static LocalisableString Refresh => new TranslatableString(getKey(@"refresh"), @"Refresh");

        /// <summary>
        /// "Open folder"
        /// </summary>
        public static LocalisableString OpenDirectory => new TranslatableString(getKey(@"open_directory"), @"Open folder");

        /// <summary>
        /// "Close"
        /// </summary>
        public static LocalisableString Close => new TranslatableString(getKey(@"close"), @"Close");

        /// <summary>
        /// "Statistics"
        /// </summary>
        public static LocalisableString TabStatistics => new TranslatableString(getKey(@"tab_statistics"), @"Statistics");

        /// <summary>
        /// "Beatmaps"
        /// </summary>
        public static LocalisableString TabBeatmaps => new TranslatableString(getKey(@"tab_beatmaps"), @"Beatmaps");

        /// <summary>
        /// "Skins"
        /// </summary>
        public static LocalisableString TabSkins => new TranslatableString(getKey(@"tab_skins"), @"Skins");

        /// <summary>
        /// "Collections"
        /// </summary>
        public static LocalisableString TabCollections => new TranslatableString(getKey(@"tab_collections"), @"Collections");

        /// <summary>
        /// "Replays"
        /// </summary>
        public static LocalisableString TabReplays => new TranslatableString(getKey(@"tab_replays"), @"Replays");

        /// <summary>
        /// "Rulesets"
        /// </summary>
        public static LocalisableString TabRulesets => new TranslatableString(getKey(@"tab_rulesets"), @"Rulesets");

        /// <summary>
        /// "Settings"
        /// </summary>
        public static LocalisableString TabSettings => new TranslatableString(getKey(@"tab_settings"), @"Settings");

        /// <summary>
        /// "Copy"
        /// </summary>
        public static LocalisableString Copy => new TranslatableString(getKey(@"copy"), @"Copy");

        /// <summary>
        /// "Sync"
        /// </summary>
        public static LocalisableString Sync => new TranslatableString(getKey(@"sync"), @"Sync");

        /// <summary>
        /// "Move"
        /// </summary>
        public static LocalisableString Move => new TranslatableString(getKey(@"move"), @"Move");

        public static LocalisableString CopySelected(int count) => new TranslatableString(getKey(@"copy_selected"), @"Copy selected items ({0})", count);

        public static LocalisableString MoveSelected(int count) => new TranslatableString(getKey(@"move_selected"), @"Move selected replays ({0})", count);

        public static LocalisableString DeleteSelected(int count) => new TranslatableString(getKey(@"delete_selected"), @"Delete selected items ({0})", count);

        public static LocalisableString DeleteSelectedHeader(int count) => new TranslatableString(getKey(@"delete_selected_header"), @"Delete {0} selected item(s)?", count);

        public static LocalisableString DeleteSelectedBody(LocalisableString category, string instance) => new TranslatableString(getKey(@"delete_selected_body"), @"The selected items in {0} will be permanently removed from {1}. This cannot be undone.", category, instance);

        public static LocalisableString DeleteSelectedCompleted(int count) => new TranslatableString(getKey(@"delete_selected_completed"), @"Deleted {0} item(s)", count);

        /// <summary>
        /// "Show the differences between both sides, then bring them in line."
        /// </summary>
        public static LocalisableString SyncTooltip => new TranslatableString(getKey(@"sync_tooltip"), @"Show the differences between both sides, then bring them in line.");

        public static LocalisableString SyncConflict(string name) => new TranslatableString(getKey(@"sync_conflict"), @"Conflict: {0}", name);

        public static LocalisableString TransferSummary(int written, int skipped, int conflicts) => new TranslatableString(getKey(@"transfer_summary"), @"Copied: {0} · Skipped: {1} · Conflicts: {2}", written, skipped, conflicts);

        /// <summary>
        /// "Reverse direction"
        /// </summary>
        public static LocalisableString ReverseDirection => new TranslatableString(getKey(@"reverse_direction"), @"Reverse direction");

        /// <summary>
        /// "Search"
        /// </summary>
        public static LocalisableString SearchPlaceholder => new TranslatableString(getKey(@"search_placeholder"), @"Search");

        /// <summary>
        /// "Client version"
        /// </summary>
        public static LocalisableString StatisticsClientVersion => new TranslatableString(getKey(@"statistics_client_version"), @"Client version");

        /// <summary>
        /// "Database version"
        /// </summary>
        public static LocalisableString StatisticsDatabaseVersion => new TranslatableString(getKey(@"statistics_database_version"), @"Database version");

        /// <summary>
        /// "Beatmap sets"
        /// </summary>
        public static LocalisableString StatisticsBeatmapSets => new TranslatableString(getKey(@"statistics_beatmap_sets"), @"Beatmap sets");

        /// <summary>
        /// "Difficulties"
        /// </summary>
        public static LocalisableString StatisticsDifficulties => new TranslatableString(getKey(@"statistics_difficulties"), @"Difficulties");

        /// <summary>
        /// "Skins"
        /// </summary>
        public static LocalisableString StatisticsSkins => new TranslatableString(getKey(@"statistics_skins"), @"Skins");

        /// <summary>
        /// "Collections"
        /// </summary>
        public static LocalisableString StatisticsCollections => new TranslatableString(getKey(@"statistics_collections"), @"Collections");

        /// <summary>
        /// "Replays"
        /// </summary>
        public static LocalisableString StatisticsReplays => new TranslatableString(getKey(@"statistics_replays"), @"Replays");

        /// <summary>
        /// "Rulesets"
        /// </summary>
        public static LocalisableString StatisticsRulesets => new TranslatableString(getKey(@"statistics_rulesets"), @"Rulesets");

        /// <summary>
        /// "Storage used"
        /// </summary>
        public static LocalisableString StatisticsStorage => new TranslatableString(getKey(@"statistics_storage"), @"Storage used");

        /// <summary>
        /// "Unknown"
        /// </summary>
        public static LocalisableString Unknown => new TranslatableString(getKey(@"unknown"), @"Unknown");

        /// <summary>
        /// "Hide"
        /// </summary>
        public static LocalisableString HideDifficulty => new TranslatableString(getKey(@"hide_difficulty"), @"Hide");

        /// <summary>
        /// "Show"
        /// </summary>
        public static LocalisableString ShowDifficulty => new TranslatableString(getKey(@"show_difficulty"), @"Show");

        /// <summary>
        /// "Export"
        /// </summary>
        public static LocalisableString Export => new TranslatableString(getKey(@"export"), @"Export");

        /// <summary>
        /// "Delete"
        /// </summary>
        public static LocalisableString Delete => new TranslatableString(getKey(@"delete"), @"Delete");

        /// <summary>
        /// "Delete {0}?"
        /// </summary>
        public static LocalisableString DeleteHeader(string name) => new TranslatableString(getKey(@"delete_header"), @"Delete {0}?", name);

        /// <summary>
        /// "This permanently removes the item from the selected installation. This cannot be undone."
        /// </summary>
        public static LocalisableString DeleteBody => new TranslatableString(getKey(@"delete_body"), @"This permanently removes the item from the selected installation. This cannot be undone.");

        /// <summary>
        /// "Remove from collection"
        /// </summary>
        public static LocalisableString RemoveFromCollection => new TranslatableString(getKey(@"remove_from_collection"), @"Remove from collection");

        /// <summary>
        /// "Edit"
        /// </summary>
        public static LocalisableString Edit => new TranslatableString(getKey(@"edit"), @"Edit");

        /// <summary>
        /// "Edit {0}"
        /// </summary>
        public static LocalisableString EditSetting(string key) => new TranslatableString(getKey(@"edit_setting"), @"Edit {0}", key);

        /// <summary>
        /// "Loading..."
        /// </summary>
        public static LocalisableString Loading => new TranslatableString(getKey(@"loading"), @"Loading...");

        /// <summary>
        /// "No items match the search"
        /// </summary>
        public static LocalisableString NoSearchResults => new TranslatableString(getKey(@"no_search_results"), @"No items match the search");

        /// <summary>
        /// "This installation contains no {0}"
        /// </summary>
        public static LocalisableString NoContent(LocalisableString content) => new TranslatableString(getKey(@"no_content"), @"This installation contains no {0}", content);

        /// <summary>
        /// "Showing {0}–{1} of {2} matches"
        /// </summary>
        public static LocalisableString ShowingRange(int start, int end, int total) => new TranslatableString(getKey(@"showing_range"), @"Showing {0}–{1} of {2} matches", start, end, total);

        /// <summary>
        /// "Nothing selected"
        /// </summary>
        public static LocalisableString NothingSelected => new TranslatableString(getKey(@"nothing_selected"), @"Nothing selected");

        /// <summary>
        /// "Copied {0} item(s)"
        /// </summary>
        public static LocalisableString TransferCompleted(int count) => new TranslatableString(getKey(@"transfer_completed"), @"Copied {0} item(s)", count);

        /// <summary>
        /// "Moved {0} item(s)"
        /// </summary>
        public static LocalisableString MoveCompleted(int count) => new TranslatableString(getKey(@"move_completed"), @"Moved {0} item(s)", count);

        /// <summary>
        /// "Failed to transfer items: {0}"
        /// </summary>
        public static LocalisableString TransferFailed(string reason) => new TranslatableString(getKey(@"transfer_failed"), @"Failed to transfer items: {0}", reason);

        /// <summary>
        /// "The operation failed: {0}"
        /// </summary>
        public static LocalisableString OperationFailed(string reason) => new TranslatableString(getKey(@"operation_failed"), @"The operation failed: {0}", reason);

        /// <summary>
        /// "Nothing to do"
        /// </summary>
        public static LocalisableString NothingToDo => new TranslatableString(getKey(@"nothing_to_do"), @"Nothing to do");

        /// <summary>
        /// "Bring both sides in line"
        /// </summary>
        public static LocalisableString SyncHeader => new TranslatableString(getKey(@"sync_header"), @"Bring both sides in line");

        /// <summary>
        /// "Items are matched by their content. Selected differences are copied to the side which is missing them."
        /// </summary>
        public static LocalisableString SyncDescription => new TranslatableString(getKey(@"sync_description"), @"Items are matched by their content. Selected differences are copied to the side which is missing them.");

        /// <summary>
        /// "Only in {0}"
        /// </summary>
        public static LocalisableString SyncOnlyIn(string side) => new TranslatableString(getKey(@"sync_only_in"), @"Only in {0}", side);

        /// <summary>
        /// "Apply"
        /// </summary>
        public static LocalisableString Apply => new TranslatableString(getKey(@"apply"), @"Apply");

        /// <summary>
        /// "Cancel"
        /// </summary>
        public static LocalisableString Cancel => new TranslatableString(getKey(@"cancel"), @"Cancel");

        /// <summary>
        /// "Select"
        /// </summary>
        public static LocalisableString Select => new TranslatableString(getKey(@"select"), @"Select");

        /// <summary>
        /// "Select all"
        /// </summary>
        public static LocalisableString SelectAll => new TranslatableString(getKey(@"select_all"), @"Select all");

        /// <summary>
        /// "Built-in skin"
        /// </summary>
        public static LocalisableString BuiltInSkin => new TranslatableString(getKey(@"built_in_skin"), @"Built-in skin");

        /// <summary>
        /// "Legacy skin"
        /// </summary>
        public static LocalisableString LegacySkin => new TranslatableString(getKey(@"legacy_skin"), @"Legacy skin");

        /// <summary>
        /// "Value type: {0}"
        /// </summary>
        public static LocalisableString SettingTypeTooltip(string type) => new TranslatableString(getKey(@"setting_type_tooltip"), @"Value type: {0}", type);

        /// <summary>
        /// "Key: {0}
        /// Type: {1}"
        /// </summary>
        public static LocalisableString SettingTooltip(string key, string type) => new TranslatableString(getKey(@"setting_tooltip"), @"Key: {0}
Type: {1}", key, type);

        /// <summary>
        /// "Boolean"
        /// </summary>
        public static LocalisableString SettingTypeBoolean => new TranslatableString(getKey(@"setting_type_boolean"), @"Boolean");

        /// <summary>
        /// "Number"
        /// </summary>
        public static LocalisableString SettingTypeNumber => new TranslatableString(getKey(@"setting_type_number"), @"Number");

        /// <summary>
        /// "Text"
        /// </summary>
        public static LocalisableString SettingTypeText => new TranslatableString(getKey(@"setting_type_text"), @"Text");

        /// <summary>
        /// "Save"
        /// </summary>
        public static LocalisableString Save => new TranslatableString(getKey(@"save"), @"Save");

        private static string getKey(string key) => $@"{prefix}:{key}";
    }
}
