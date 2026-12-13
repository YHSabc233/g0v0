// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Localisation;
using osu.Game.Graphics.Containers;
using osu.Game.Localisation;
using osu.Game.Overlays;
using osuTK;

namespace osu.Game.Screens.Manage
{
    /// <summary>
    /// The searchable, scrollable list of entries of a single content category.
    /// </summary>
    public partial class ManageContentList : Container
    {
        /// <summary>
        /// The number of entries which are drawn at once.
        /// </summary>
        /// <remarks>
        /// Entries beyond this are still transferred when transferring everything, but only the first ones are built as
        /// drawables so that installations with tens of thousands of beatmaps stay responsive.
        /// </remarks>
        public const int MAX_VISIBLE_ROWS = 200;

        private readonly FillFlowContainer flow;
        private readonly ManageRowText emptyText;
        private readonly ManageRowText loadingText;
        private readonly ManageRowText limitText;
        private readonly Container limitContainer;
        private readonly Box limitBackground;

        private readonly List<ManageEntryRow> rows = new List<ManageEntryRow>();

        private string searchTerm = string.Empty;
        private LocalisableString emptyContentText;

        /// <summary>
        /// Every entry of the list, whether or not it is currently drawn.
        /// </summary>
        public IReadOnlyList<ManageEntryRow> Rows => rows;

        public ManageContentList()
        {
            RelativeSizeAxes = Axes.Both;

            AddInternal(new OsuScrollContainer
            {
                RelativeSizeAxes = Axes.Both,
                Child = flow = new FillFlowContainer
                {
                    RelativeSizeAxes = Axes.X,
                    AutoSizeAxes = Axes.Y,
                    Direction = FillDirection.Vertical,
                    Spacing = new Vector2(0, 1),
                    Padding = new MarginPadding { Bottom = 20 },
                },
            });

            AddInternal(emptyText = new ManageRowText(ManageEntryRow.PRIMARY_TEXT_SIZE, dim: true)
            {
                Anchor = Anchor.Centre,
                Origin = Anchor.Centre,
                Text = ManageScreenStrings.Loading,
            });

            AddInternal(loadingText = new ManageRowText(ManageEntryRow.PRIMARY_TEXT_SIZE, dim: true)
            {
                Anchor = Anchor.Centre,
                Origin = Anchor.Centre,
                Alpha = 0,
                Text = ManageScreenStrings.Loading,
            });

            AddInternal(limitContainer = new Container
            {
                Anchor = Anchor.BottomCentre,
                Origin = Anchor.BottomCentre,
                RelativeSizeAxes = Axes.X,
                AutoSizeAxes = Axes.Y,
                Alpha = 0,
                Children = new Drawable[]
                {
                    limitBackground = new Box { RelativeSizeAxes = Axes.Both },
                    limitText = new ManageRowText(11, dim: true) { Padding = new MarginPadding { Vertical = 4, Horizontal = 10 } },
                },
            });
        }

        [BackgroundDependencyLoader]
        private void load(OverlayColourProvider colours)
        {
            limitBackground.Colour = colours.Background5;
        }

        /// <summary>
        /// Replaces the entries shown by the list.
        /// </summary>
        public void SetRows(IEnumerable<ManageEntryRow> newRows)
        {
            flow.Clear(false);

            foreach (ManageEntryRow row in rows)
                row.Dispose();

            rows.Clear();
            rows.AddRange(newRows);

            applyFilter();
        }

        /// <summary>
        /// The message shown when the installation has nothing to display at all.
        /// </summary>
        public LocalisableString EmptyContentText
        {
            set
            {
                emptyContentText = value;
                applyFilter();
            }
        }

        public void Search(string term)
        {
            searchTerm = term;
            applyFilter();
        }

        /// <summary>
        /// Shows or hides the loading indicator, which covers the list while its entries are being read.
        /// </summary>
        public void SetLoading(bool loading)
        {
            loadingText.FadeTo(loading ? 1 : 0, 150);
            flow.FadeTo(loading ? 0.3f : 1, 150);
        }

        private void applyFilter()
        {
            if (!IsLoaded)
            {
                Schedule(applyFilter);
                return;
            }

            string[] terms = searchTerm.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

            List<ManageEntryRow> matching = rows.Where(r => ManageEntry.Matches(r.SearchText, terms)).ToList();
            List<ManageEntryRow> visible = matching.Take(MAX_VISIBLE_ROWS).ToList();

            flow.Clear(false);
            flow.AddRange(visible);

            if (rows.Count == 0)
            {
                emptyText.Text = emptyContentText;
                emptyText.FadeTo(LocalisableString.IsNullOrEmpty(emptyContentText) ? 0 : 1, 150);
                limitContainer.FadeTo(0, 100);
                return;
            }

            emptyText.Text = ManageScreenStrings.NoSearchResults;
            emptyText.FadeTo(matching.Count == 0 ? 1 : 0, 150);

            bool limited = matching.Count > MAX_VISIBLE_ROWS;

            if (limited)
                limitText.Text = ManageScreenStrings.ShowingFirst(MAX_VISIBLE_ROWS, matching.Count);

            limitContainer.FadeTo(limited ? 1 : 0, 150);
        }
    }
}
