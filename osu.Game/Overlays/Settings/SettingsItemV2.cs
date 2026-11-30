// Copyright (c) ppy Pty Ltd <contact@ppy.sh> & GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE & LICENCE-OSU file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Localisation;
using osu.Game.Graphics.UserInterfaceV2;
using osu.Game.Overlays.Settings.Templates;
using osu.Game.Overlays.Settings.Templates.Stable;

namespace osu.Game.Overlays.Settings
{
    public sealed partial class SettingsItemV2 : CompositeDrawable, ISettingsItem, IConditionalFilterable
    {
        public readonly IFormControl Control;

        private Drawable? templateDrawable;

        /// <summary>
        /// Whether a revert button should be displayed when the control is modified away from default state.
        /// </summary>
        public bool ShowRevertToDefaultButton { get; init; } = true;

        /// <summary>
        /// A note to display underneath the setting.
        /// </summary>
        public readonly Bindable<SettingsNote.Data?> Note = new Bindable<SettingsNote.Data?>();

        public SettingsItemV2(IFormControl control)
        {
            Control = control;

            RelativeSizeAxes = Axes.X;
            AutoSizeAxes = Axes.Y;
        }

        [BackgroundDependencyLoader(true)]
        private void load(ISettingsTemplate? template)
        {
            templateDrawable = template?.CreateItemTemplate(this);

            if (templateDrawable != null && templateDrawable is not LazerSettingsTemplate.LazerSettingsItem)
            {
                if (Control is ISettingsControlTemplateTarget { RequiresControlLifecycle: true })
                {
                    InternalChildren = new[]
                    {
                        new Container
                        {
                            Alpha = 0,
                            BypassAutoSizeAxes = Axes.Both,
                            Child = (Drawable)Control,
                        },
                        templateDrawable,
                    };
                }
                else
                {
                    InternalChild = templateDrawable;
                }

                return;
            }

            InternalChild = templateDrawable ??= LazerSettingsTemplate.DEFAULT.CreateItemTemplate(this)!;
        }

        internal void NotifySettingChanged() => SettingChanged?.Invoke();

        #region ISettingsItem

        public bool HasClassicDefault => ApplyClassicDefault != null;

        /// <summary>
        /// If set, this setting is considered as having a "classic" default value,
        /// and this is the function for overwriting the control with that value.
        /// </summary>
        public Action<IFormControl>? ApplyClassicDefault { get; set; }

        void ISettingsItem.ApplyClassicDefault() => ApplyClassicDefault?.Invoke(Control);

        public void ApplyDefault()
        {
            if (!Control.IsDisabled)
                Control.SetDefault();
        }

        public event Action? SettingChanged;

        #endregion

        #region Filtering

        public const string CLASSIC_DEFAULT_SEARCH_TERM = @"has-classic-default";

        public IEnumerable<string> Keywords { get; init; } = Enumerable.Empty<string>();

        public IEnumerable<LocalisableString> FilterTerms
        {
            get
            {
                if (templateDrawable is IHasFilterTerms templateFilterTerms)
                    return templateFilterTerms.FilterTerms;

                var filterTerms = new List<LocalisableString>(Keywords.Select(k => (LocalisableString)k));
                filterTerms.AddRange(Control.FilterTerms);

                if (HasClassicDefault)
                    filterTerms.Add(CLASSIC_DEFAULT_SEARCH_TERM);

                return filterTerms;
            }
        }

        private bool matchingFilter = true;

        public bool MatchingFilter
        {
            get => matchingFilter;
            set
            {
                bool wasPresent = IsPresent;

                matchingFilter = value;

                if (templateDrawable is StableSettingsItem stableItem)
                    stableItem.OnMatchingFilterChanged(value);

                if (IsPresent != wasPresent)
                    Invalidate(Invalidation.Presence);
            }
        }

        public override bool IsPresent => base.IsPresent && MatchingFilter;

        public bool FilteringActive { get; set; }

        public BindableBool CanBeShown { get; } = new BindableBool(true);

        IBindable<bool> IConditionalFilterable.CanBeShown => CanBeShown;

        #endregion
    }
}
