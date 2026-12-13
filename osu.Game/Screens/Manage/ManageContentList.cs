// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Localisation;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.UserInterface.PageSelector;
using osu.Game.Localisation;
using osuTK;

namespace osu.Game.Screens.Manage
{
    public partial class ManageContentList : Container
    {
        private const int page_size = 200;

        internal sealed record Item(string Key, string DisplayName, string SearchText, Func<ManageEntryRow> CreateRow, bool CanSelect = true);

        private readonly OsuScrollContainer scroll;
        private readonly FillFlowContainer flow;
        private readonly ManageRowText emptyText;
        private readonly ManageRowText loadingText;
        private readonly ManageRowText rangeText;
        private readonly PageSelector pager;
        private readonly Container footer;
        private readonly HashSet<string> selectedKeys = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> expandedKeys = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<ManageEntryRow> rows = new List<ManageEntryRow>();

        private IReadOnlyList<Item> items = Array.Empty<Item>();
        private List<Item> matching = new List<Item>();
        private string searchTerm = string.Empty;
        private bool updatingPage;
        private bool updatingSelection;

        internal IReadOnlyList<Item> Items => items;
        public IReadOnlyList<ManageEntryRow> Rows => rows;
        public IEnumerable<string> SelectedKeys => selectedKeys;
        public LocalisableString EmptyContentText { get; set; }
        public event Action? SelectionChanged;

        public ManageContentList()
        {
            RelativeSizeAxes = Axes.Both;

            AddInternal(new GridContainer
            {
                RelativeSizeAxes = Axes.Both,
                RowDimensions = new[] { new Dimension(), new Dimension(GridSizeMode.AutoSize) },
                Content = new[]
                {
                    new Drawable[]
                    {
                        scroll = new OsuScrollContainer
                        {
                            RelativeSizeAxes = Axes.Both,
                            Child = flow = new FillFlowContainer
                            {
                                RelativeSizeAxes = Axes.X,
                                AutoSizeAxes = Axes.Y,
                                Direction = FillDirection.Vertical,
                                Spacing = new Vector2(0, 1),
                            },
                        },
                    },
                    new Drawable[]
                    {
                        footer = new Container
                        {
                            RelativeSizeAxes = Axes.X,
                            AutoSizeAxes = Axes.Y,
                            Child = new FillFlowContainer
                            {
                                Anchor = Anchor.TopCentre,
                                Origin = Anchor.TopCentre,
                                AutoSizeAxes = Axes.Both,
                                Direction = FillDirection.Vertical,
                                Spacing = new Vector2(3),
                                Padding = new MarginPadding { Top = 4 },
                                Children = new Drawable[]
                                {
                                    pager = new PageSelector { Anchor = Anchor.TopCentre, Origin = Anchor.TopCentre },
                                    rangeText = new ManageRowText(11, dim: true, fill: false) { Anchor = Anchor.TopCentre, Origin = Anchor.TopCentre },
                                },
                            },
                        },
                    },
                },
            });

            AddInternal(emptyText = new ManageRowText(ManageEntryRow.PRIMARY_TEXT_SIZE, dim: true)
            {
                Anchor = Anchor.Centre,
                Origin = Anchor.Centre,
            });

            AddInternal(loadingText = new ManageRowText(ManageEntryRow.PRIMARY_TEXT_SIZE, dim: true)
            {
                Anchor = Anchor.Centre,
                Origin = Anchor.Centre,
                Alpha = 0,
                Text = ManageScreenStrings.Loading,
            });

            footer.Alpha = 0;
            pager.CurrentPage.BindValueChanged(_ =>
            {
                if (!updatingPage)
                    showPage();
            });
        }

        internal void SetItems(IReadOnlyList<Item> newItems)
        {
            items = newItems;
            selectedKeys.Clear();
            expandedKeys.Clear();
            applyFilter();
            SelectionChanged?.Invoke();
        }

        public void Search(string term)
        {
            if (searchTerm == term)
                return;

            searchTerm = term;
            selectedKeys.Clear();
            applyFilter();
            SelectionChanged?.Invoke();
        }

        public void ToggleSelectMatches()
        {
            bool select = matching.Any(item => item.CanSelect && !selectedKeys.Contains(item.Key));
            selectedKeys.Clear();

            if (select)
                selectedKeys.UnionWith(matching.Where(item => item.CanSelect).Select(item => item.Key));

            updatingSelection = true;
            foreach (ManageEntryRow row in rows)
            {
                if (!row.Selected.Disabled)
                    row.Selected.Value = selectedKeys.Contains(row.Key);
            }
            updatingSelection = false;

            SelectionChanged?.Invoke();
        }

        public void SetLoading(bool loading)
        {
            loadingText.FadeTo(loading ? 1 : 0, 150);
            flow.FadeTo(loading ? 0.3f : 1, 150);
        }

        private void applyFilter()
        {
            string[] terms = searchTerm.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            matching = items.Where(item => ManageEntry.Matches(item.SearchText, terms)).ToList();

            updatingPage = true;
            pager.AvailablePages.Value = Math.Max(1, (matching.Count + page_size - 1) / page_size);
            pager.CurrentPage.Value = 0;
            updatingPage = false;

            emptyText.Text = items.Count == 0 ? EmptyContentText : ManageScreenStrings.NoSearchResults;
            emptyText.Alpha = matching.Count == 0 ? 1 : 0;
            footer.Alpha = matching.Count > page_size ? 1 : 0;
            showPage();
        }

        private void showPage()
        {
            flow.Clear();
            rows.Clear();
            int start = pager.CurrentPage.Value * page_size;
            int end = Math.Min(start + page_size, matching.Count);

            for (int i = start; i < end; i++)
            {
                Item item = matching[i];
                ManageEntryRow row = item.CreateRow();
                if (item.CanSelect)
                    row.Selected.Value = selectedKeys.Contains(item.Key);
                row.Expanded.Value = expandedKeys.Contains(item.Key);
                row.Selected.BindValueChanged(change =>
                {
                    if (updatingSelection || !item.CanSelect)
                        return;

                    if (change.NewValue)
                        selectedKeys.Add(item.Key);
                    else
                        selectedKeys.Remove(item.Key);

                    SelectionChanged?.Invoke();
                });
                row.Expanded.BindValueChanged(change =>
                {
                    if (change.NewValue)
                        expandedKeys.Add(item.Key);
                    else
                        expandedKeys.Remove(item.Key);
                });
                rows.Add(row);
            }

            flow.AddRange(rows);
            scroll.ScrollToStart(false);
            rangeText.Text = ManageScreenStrings.ShowingRange(start + 1, end, matching.Count);
        }
    }
}
