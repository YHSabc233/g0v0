// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Effects;
using osu.Framework.Graphics.UserInterface;
using osu.Framework.Localisation;
using osu.Game.Graphics.Sprites;
using osu.Game.Graphics.UserInterfaceV2;
using M = osu.Game.Overlays.Settings.Templates.Stable.StableOptionsMetrics;

namespace osu.Game.Overlays.Settings.Templates.Stable
{
    /// <summary>
    /// The legacy options dropdown: "Label:" followed by a flat translucent black box taking the rest of the row.
    /// </summary>
    public partial class StableDropdown<T> : StableSettingsControlItem
    {
        private readonly FormDropdown<T> control;

        public StableDropdown(SettingsItemV2 item, FormDropdown<T> control)
            : base(item)
        {
            this.control = control;
        }

        private TruncatingSpriteText label = null!;
        private StableDropdownControl<T> dropdown = null!;
        private Container dropdownHolder = null!;
        private Drawable? menuProxy;
        private IBindableList<T>? boundItemSource;
        private NotifyCollectionChangedEventHandler? deferredItemSourceHandler;

        [Resolved(canBeNull: true)]
        private SettingsFlyoutLayer? flyoutLayer { get; set; }

        public override LocalisableString TooltipContent => control.HintText;

        protected override IEnumerable<LocalisableString> GetControlFilterTerms()
        {
            yield return control.Caption;

            foreach (var item in boundItemSource ?? control.GetTemplateItemSource())
                yield return control.GenerateTemplateItemText(item);
        }

        protected override Drawable CreateContent()
        {
            var grid = new GridContainer
            {
                RelativeSizeAxes = Axes.X,
                AutoSizeAxes = Axes.Y,
                ColumnDimensions = new[]
                {
                    new Dimension(GridSizeMode.AutoSize, maxSize: 200),
                    new Dimension(GridSizeMode.Absolute, M.DROPDOWN_LABEL_GAP),
                    new Dimension(),
                },
                RowDimensions = new[] { new Dimension(GridSizeMode.AutoSize) },
                Content = new[]
                {
                    new[]
                    {
                        label = new TruncatingSpriteText
                        {
                            // Dropdown labels end with a colon ("Resolution:", "Frame limiter:").
                            Text = LocalisableString.Interpolate($"{control.Caption}:"),
                            Font = M.Font(M.LABEL_FONT_SIZE),
                            MaxWidth = 200,
                        },
                        Empty(),
                        // and so does the open list.
                        dropdownHolder = new Container
                        {
                            RelativeSizeAxes = Axes.X,
                            Child = dropdown = new StableDropdownControl<T>
                            {
                                RelativeSizeAxes = Axes.X,
                                ItemLabel = control.GenerateTemplateItemText,
                                Current = control.Current,
                                AlwaysShowSearchBar = control.AlwaysShowSearchBar,
                                AllowNonContiguousMatching = control.AllowNonContiguousMatching,
                            },
                        },
                    },
                },
            };

            dropdown.Current.ValueChanged += _ => NotifySettingChanged();
            attachItemSource(control.GetTemplateItemSource());

            control.ItemSourceAssigned += attachItemSource;
            control.CurrentAssigned += onCurrentAssigned;

            return grid;
        }

        private void onCurrentAssigned(Bindable<T> newCurrent) => dropdown.Current = newCurrent;

        private void attachItemSource(IBindableList<T> source)
        {
            detachDeferredItemSource();
            boundItemSource = source;

            // Binding Dropdown<T>.ItemSource to an initially empty list causes ensureItemSelectionIsValid()
            // to overwrite Current.Value with default. Defer binding until items arrive.
            if (source.Count > 0)
            {
                dropdown.ItemSource = source;
                return;
            }

            deferredItemSourceHandler = (_, _) =>
            {
                if (source.Count == 0)
                    return;

                detachDeferredItemSource();
                dropdown.ItemSource = source;
            };
            source.CollectionChanged += deferredItemSourceHandler;
        }

        private void detachDeferredItemSource()
        {
            if (deferredItemSourceHandler == null || boundItemSource == null)
                return;

            boundItemSource.CollectionChanged -= deferredItemSourceHandler;
            deferredItemSourceHandler = null;
        }

        protected override void Update()
        {
            base.Update();

            // centre the box on the label, so the selected item's text lines up with the label beside it.
            float offset = (label.DrawHeight - dropdown.HeaderHeight) / 2;
            dropdown.Y = offset;

            dropdownHolder.Height = label.DrawHeight;
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            // draw the list in the panel's flyout layer, in front of the options below it.
            flyoutLayer?.Add(menuProxy = dropdown.CreateMenuProxy());

            dropdown.MenuStateChanged += state => Schedule(() =>
            {
                if (state == MenuState.Open)
                    bringToFront();
                else
                    restoreDepths();
            });
        }

        private readonly List<Action> depthRestores = new List<Action>();

        /// <summary>
        /// The proxy only draws the list above the following settings; input still follows the hierarchy, where the following rows,
        /// subsections and sections come later and so take the cursor first. While the list is open, this row and each container holding it
        /// move in front of their siblings. Flows lay out by insertion order, not depth, so nothing moves.
        /// </summary>
        private void bringToFront()
        {
            restoreDepths();

            Drawable child = this;

            while (child.Parent != null)
            {
                if (child is SettingsSection section)
                {
                    if (section.FindClosestParent<SettingsPanel.SettingsSectionsContainer>() is SettingsPanel.SettingsSectionsContainer sections)
                        raise(sections, section);
                    break;
                }

                // move in front of siblings, and lift plain clipping masks on ancestor flows/containers so the open menu can receive clicks.
                if (child.Parent is Container<Drawable> container and not SettingsSubsection)
                {
                    raise(container, child);

                    if (container.Masking && container.BorderThickness == 0 && container.EdgeEffect.Type == EdgeEffectType.None)
                    {
                        container.Masking = false;
                        depthRestores.Add(() => container.Masking = true);
                    }
                }

                child = child.Parent;
            }
        }

        private void raise<TChild>(Container<TChild> container, TChild child)
            where TChild : Drawable
        {
            // a container's internal children (outside its Content) keep their depth.
            // Children is a SortedList whose Contains() matches by depth and ChildID, so an internal child (e.g. a section's frame)
            // can falsely match one of the content's children; compare by reference instead.
            if (!isContentChild(container, child))
                return;

            float original = child.Depth;
            float front = container.Children.Min(c => c.Depth) - 1;

            if (front >= original)
                return;

            container.ChangeChildDepth(child, front);
            depthRestores.Add(() =>
            {
                if (isContentChild(container, child))
                    container.ChangeChildDepth(child, original);
            });
        }

        private static bool isContentChild<TChild>(Container<TChild> container, TChild child)
            where TChild : Drawable
        {
            foreach (var c in container.Children)
            {
                if (ReferenceEquals(c, child))
                    return true;
            }

            return false;
        }

        private void restoreDepths()
        {
            foreach (var restore in depthRestores)
                restore();
            depthRestores.Clear();
        }

        public override void OnMatchingFilterChanged(bool matching)
        {
            base.OnMatchingFilterChanged(matching);

            // ReSharper disable once ConditionalAccessQualifierIsNonNullableAccordingToAPIContract (filtering can happen before load)
            if (!matching)
                dropdown?.CloseMenu();
        }

        protected override void Dispose(bool isDisposing)
        {
            detachDeferredItemSource();
            control.ItemSourceAssigned -= attachItemSource;
            control.CurrentAssigned -= onCurrentAssigned;

            if (menuProxy != null)
                flyoutLayer?.RemoveFlyout(menuProxy);

            base.Dispose(isDisposing);
        }
    }
}
