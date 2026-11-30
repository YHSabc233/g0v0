// Copyright (c) ppy Pty Ltd <contact@ppy.sh> & GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE & LICENCE-OSU file in the repository root for full licence text.

using osuTK;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using System.Collections.Generic;
using osu.Framework.Allocation;
using osu.Framework.Localisation;
using osu.Game.Overlays.Settings.Templates;

namespace osu.Game.Overlays.Settings
{
    public abstract partial class SettingsSubsection : FillFlowContainer, IFilterable
    {
        public const float VERTICAL_PADDING = (header_height - header_font_size) * 0.5f;

        protected override Container<Drawable> Content => FlowContent;

        protected readonly FillFlowContainer FlowContent;

        protected abstract LocalisableString Header { get; }

        public virtual IEnumerable<LocalisableString> FilterTerms => new[] { Header };

        public bool MatchingFilter
        {
            set => this.FadeTo(value ? 1 : 0);
        }

        public bool FilteringActive { get; set; }

        [Resolved(canBeNull: true)]
        private ISettingsTemplate? template { get; set; }

        /// <summary>
        /// The template used for this subsection's controls and chrome, as chosen by the containing <see cref="SettingsPanel"/>.
        /// Available from this subsection's <c>load</c> method onwards.
        /// </summary>
        protected ISettingsTemplate Template => template ?? LazerSettingsTemplate.DEFAULT;

        protected SettingsSubsection()
        {
            RelativeSizeAxes = Axes.X;
            AutoSizeAxes = Axes.Y;
            Direction = FillDirection.Vertical;

            FlowContent = new FillFlowContainer
            {
                Direction = FillDirection.Vertical,
                Spacing = new Vector2(0, SettingsSection.ITEM_SPACING_V2),
                RelativeSizeAxes = Axes.X,
                AutoSizeAxes = Axes.Y,
            };
        }

        private const int header_height = LazerSettingsTemplate.SUBSECTION_HEADER_HEIGHT;
        private const int header_font_size = LazerSettingsTemplate.SUBSECTION_HEADER_FONT_SIZE;

        [BackgroundDependencyLoader]
        private void load()
        {
            AddRangeInternal(new[]
            {
                CreateHeader(),
                // Separate container to ensure margin remains even if FlowContent is hidden.
                new Container
                {
                    RelativeSizeAxes = Axes.X,
                    AutoSizeAxes = Axes.Y,
                    Margin = new MarginPadding { Top = SettingsSection.ITEM_SPACING_V2 },
                    Child = FlowContent
                },
            });
        }

        protected virtual Drawable CreateHeader() => Template.CreateSubsectionHeader(Header);
    }
}
