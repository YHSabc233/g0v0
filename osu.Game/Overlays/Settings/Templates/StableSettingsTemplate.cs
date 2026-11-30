// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Localisation;
using osu.Game.Graphics.UserInterfaceV2;
using osu.Game.Overlays.Settings.Sections;
using osu.Game.Overlays.Settings.Templates.Stable;
using Vector2 = osuTK.Vector2;

namespace osu.Game.Overlays.Settings.Templates
{
    public class StableSettingsTemplate : ISettingsTemplate, ISettingsControlVisitor
    {
        public static readonly StableSettingsTemplate DEFAULT = new StableSettingsTemplate();

        public Drawable? CreateItemTemplate(SettingsItemV2 item)
            => item.Control is ISettingsControlTemplateTarget target ? target.AcceptTemplateVisitor(item, this) : null;

        public Drawable? CreateButtonTemplate(SettingsButtonV2 button) => new StableButton(button);

        public Drawable CreateNoteTemplate(SettingsNote note) => new StableNote(note);

        Drawable ISettingsControlVisitor.VisitCheckBox(SettingsItemV2 item, FormCheckBox control) => new StableCheckbox(item, control);

        Drawable ISettingsControlVisitor.VisitSlider<T>(SettingsItemV2 item, FormSliderBar<T> control)
            => new StableSlider<T>(item, control);

        Drawable ISettingsControlVisitor.VisitDropdown<T>(SettingsItemV2 item, FormDropdown<T> control)
            => new StableDropdown<T>(item, control);

        Drawable ISettingsControlVisitor.VisitTextBox(SettingsItemV2 item, FormTextBox control) => new StableTextBox(item, control);

        public bool UseStableLayouts => true;

        public Drawable CreateSubsectionHeader(LocalisableString header) => new StableSubsectionHeader(header);

        public ISettingsSectionFrame CreateSectionFrame(LocalisableString header, Drawable content) => new StableSectionFrame(header, content);

        public Drawable CreatePanelBackground() => new Box
        {
            Anchor = Anchor.TopRight,
            Origin = Anchor.TopRight,
            Scale = new Vector2(2, 1), // over-extend to the left for transitions
            RelativeSizeAxes = Axes.Both,
            Colour = StableOptionsMetrics.PANEL_BACKGROUND,
        };

        public Drawable CreatePanelHeader(LocalisableString title, LocalisableString description) => new StablePanelHeader(title, description);

        public Drawable CreatePinnedHeaderBackground() => new Box
        {
            RelativeSizeAxes = Axes.Both,
            Colour = StableOptionsMetrics.PINNED_HEADER_BACKGROUND,
        };

        public SettingsSearchTextBox CreateSearchTextBox() => new StableSearchBar.StableSearchTextBox();

        public Drawable CreateSearchBar(SettingsSearchTextBox textBox) => new StableSearchBar(textBox);

        public SettingsSidebar CreateSidebar(bool showBackButton) => new StableSettingsSidebar();

        public Drawable? CreateRootBackButton(Action action) => new StableBackButton { Action = action };

        public ISettingsSidebarButton? CreateSidebarButton(SettingsSection section, Action action) => section is RulesetSection
            ? null
            : new StableSidebarButton(section)
            {
                Action = action,
            };

        public ISettingsSidebarButton? SelectSidebarButton(IEnumerable<ISettingsSidebarButton> buttons, SettingsSection? section)
            => section is RulesetSection
                ? buttons.FirstOrDefault(b => b.Section is RulesetGenericSection)
                : buttons.FirstOrDefault(b => b.Section == section);
    }
}
