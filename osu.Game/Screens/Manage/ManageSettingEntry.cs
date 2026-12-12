// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

namespace osu.Game.Screens.Manage
{
    /// <summary>
    /// The kind of value a setting holds, as inferred from its textual representation.
    /// </summary>
    public enum ManageSettingType
    {
        Boolean,
        Number,
        Text,
    }

    /// <summary>
    /// A single key/value pair of an installation's configuration file.
    /// </summary>
    public class ManageSettingEntry
    {
        /// <summary>
        /// The key of the setting, including the section it belongs to when there is one.
        /// </summary>
        public string Key { get; init; } = string.Empty;

        /// <summary>
        /// The section the setting is stored under, without the surrounding brackets.
        /// </summary>
        public string Section { get; init; } = string.Empty;

        /// <summary>
        /// The name of the setting, without the section prefix.
        /// </summary>
        public string Name { get; init; } = string.Empty;

        public string Value { get; set; } = string.Empty;

        public ManageSettingType Type { get; set; }

        public string SearchText { get; init; } = string.Empty;

        /// <summary>
        /// Infers the type of a configuration value from its textual representation.
        /// </summary>
        public static ManageSettingType InferType(string value)
        {
            if (string.Equals(value, @"true", System.StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, @"false", System.StringComparison.OrdinalIgnoreCase))
                return ManageSettingType.Boolean;

            if (double.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out _))
                return ManageSettingType.Number;

            return ManageSettingType.Text;
        }
    }
}
