// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using osu.Framework.Graphics;
using osu.Framework.Localisation;

namespace osu.Game.Overlays.Settings.Templates
{
    /// <summary>
    /// Provides control templates and panel/section chrome of one particular style for <see cref="SettingsPanel"/>.
    /// </summary>
    public interface ISettingsTemplate
    {
        #region Control templates

        /// <summary>
        /// Creates a visual template for <paramref name="item"/>, or <c>null</c> to use the default lazer layout.
        /// </summary>
        Drawable? CreateItemTemplate(SettingsItemV2 item);

        Drawable? CreateButtonTemplate(SettingsButtonV2 button);

        /// <summary>
        /// Creates the visual template for a <see cref="SettingsNote"/>.
        /// </summary>
        Drawable CreateNoteTemplate(SettingsNote note);

        #endregion

        #region Sections

        /// <summary>
        /// Creates the header shown at the top of a <see cref="SettingsSubsection"/>.
        /// </summary>
        Drawable CreateSubsectionHeader(LocalisableString header);

        /// <summary>
        /// Creates the frame around a <see cref="SettingsSection"/>'s <paramref name="content"/>. The frame must contain <paramref name="content"/>.
        /// </summary>
        ISettingsSectionFrame CreateSectionFrame(LocalisableString header, Drawable content);

        #endregion

        #region Composite controls

        bool UseStableLayouts { get; }

        #endregion

        #region Panel chrome

        /// <summary>
        /// Creates the background behind the panel's sections.
        /// </summary>
        Drawable CreatePanelBackground();

        /// <summary>
        /// Creates the panel's title area (scrolls away with the content).
        /// </summary>
        Drawable CreatePanelHeader(LocalisableString title, LocalisableString description);

        /// <summary>
        /// Creates the backdrop shown behind the pinned search bar once the title area has scrolled away.
        /// </summary>
        Drawable CreatePinnedHeaderBackground();

        /// <summary>
        /// Creates the search text box hosted by <see cref="CreateSearchBar"/>.
        /// </summary>
        SettingsSearchTextBox CreateSearchTextBox();

        /// <summary>
        /// Creates the pinned search bar around <paramref name="textBox"/>, which must stay focusable and receive the typed text.
        /// </summary>
        Drawable CreateSearchBar(SettingsSearchTextBox textBox);

        /// <summary>
        /// Creates the section navigation sidebar.
        /// </summary>
        SettingsSidebar CreateSidebar(bool showBackButton);

        /// <summary>
        /// Creates a back button owned by the root settings panel, or <c>null</c> if back navigation is left to the sidebar
        /// (see <see cref="CreateSidebar"/>). <paramref name="action"/> steps back one level: it closes an open sub-panel, or else the panel.
        /// </summary>
        Drawable? CreateRootBackButton(Action action);

        /// <summary>
        /// Creates a sidebar button navigating to <paramref name="section"/>,
        /// or <c>null</c> if the section should not be listed in the sidebar.
        /// </summary>
        ISettingsSidebarButton? CreateSidebarButton(SettingsSection section, Action action);

        /// <summary>
        /// Selects the sidebar button corresponding to the currently visible <paramref name="section"/>.
        /// </summary>
        ISettingsSidebarButton? SelectSidebarButton(IEnumerable<ISettingsSidebarButton> buttons, SettingsSection? section);

        #endregion
    }
}
