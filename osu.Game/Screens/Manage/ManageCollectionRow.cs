// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Linq;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Sprites;
using osu.Game.Graphics;
using osu.Game.Localisation;
using osuTK;

namespace osu.Game.Screens.Manage
{
    /// <summary>
    /// A collection of one installation, expandable into the beatmaps it references.
    /// </summary>
    public partial class ManageCollectionRow : ManageEntryRow
    {
        private const float count_width = 80;

        private readonly ManageCollectionEntry collection;
        private readonly IManageEntryActions actions;

        public ManageCollectionRow(ManageCollectionEntry collection, IManageEntryActions actions)
            : base(collection.Key, collection.Name, collection.SearchText, true, true)
        {
            this.collection = collection;
            this.actions = actions;

            Actions.Add(new ManageRowButton(OsuIcon.Delete, ManageScreenStrings.Delete, () => _ = actions.DeleteAsync(ManageContentType.Collections, collection.Key, DisplayName)));
        }

        protected override Drawable CreateRowContent() => new GridContainer
        {
            RelativeSizeAxes = Axes.X,
            AutoSizeAxes = Axes.Y,
            ColumnDimensions = new[]
            {
                new Dimension(),
                new Dimension(GridSizeMode.Absolute, count_width),
            },
            RowDimensions = new[] { new Dimension(GridSizeMode.Absolute, ROW_HEIGHT) },
            Content = new[]
            {
                new Drawable?[]
                {
                    new Container
                    {
                        RelativeSizeAxes = Axes.Both,
                        Child = new ManageRowText { Anchor = Anchor.CentreLeft, Origin = Anchor.CentreLeft, Text = collection.Name },
                    },
                    new Container
                    {
                        RelativeSizeAxes = Axes.Both,
                        Child = new ManageRowText(12, dim: true)
                        {
                            Anchor = Anchor.CentreRight,
                            Origin = Anchor.CentreRight,
                            Text = collection.BeatmapCount.ToString(),
                        },
                    },
                },
            },
        };

        protected override void AddExpansionContent(Container container)
        {
            if (collection.Beatmaps.Count == 0)
            {
                container.Add(new ManageRowText(11, dim: true) { Text = ManageScreenStrings.NoSearchResults });
                return;
            }

            container.Add(new FillFlowContainer
            {
                RelativeSizeAxes = Axes.X,
                AutoSizeAxes = Axes.Y,
                Direction = FillDirection.Vertical,
                Spacing = new Vector2(0, 2),
                ChildrenEnumerable = collection.Beatmaps.Select(createBeatmapLine),
            });
        }

        private Drawable createBeatmapLine(ManageCollectionBeatmapEntry beatmap)
        {
            return new GridContainer
            {
                RelativeSizeAxes = Axes.X,
                AutoSizeAxes = Axes.Y,
                ColumnDimensions = new[]
                {
                    new Dimension(),
                    new Dimension(GridSizeMode.Absolute, ManageRowButton.SIZE + 8),
                },
                RowDimensions = new[] { new Dimension(GridSizeMode.Absolute, ROW_HEIGHT - 8) },
                Content = new[]
                {
                    new Drawable?[]
                    {
                        new Container
                        {
                            RelativeSizeAxes = Axes.Both,
                            Child = new ManageRowText(12, dim: true) { Anchor = Anchor.CentreLeft, Origin = Anchor.CentreLeft, Text = beatmap.Description },
                        },
                        new Container
                        {
                            RelativeSizeAxes = Axes.Both,
                            Child = new ManageRowButton(FontAwesome.Solid.Minus, ManageScreenStrings.RemoveFromCollection,
                                () => _ = actions.RemoveFromCollectionAsync(collection, beatmap.Hash)),
                        },
                    },
                },
            };
        }
    }
}
