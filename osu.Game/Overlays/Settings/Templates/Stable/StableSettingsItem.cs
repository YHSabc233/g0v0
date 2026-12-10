// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Colour;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Cursor;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Input.Events;
using osu.Framework.Localisation;
using osu.Game.Graphics.Containers;
using osu.Game.Localisation;
using osuTK.Graphics;
using M = osu.Game.Overlays.Settings.Templates.Stable.StableOptionsMetrics;

namespace osu.Game.Overlays.Settings.Templates.Stable
{
    /// <summary>
    /// See <see cref="StableOptionsMetrics"/> for the sources of all metrics.
    /// </summary>
    public abstract partial class StableSettingsItem : CompositeDrawable, IHasFilterTerms, IHasCustomTooltip<LocalisableString>
    {
        /// <summary>
        /// Half of the gap between elements, less the flow spacing that <see cref="SettingsSubsection"/> already adds.
        /// </summary>
        public static readonly float ROW_PADDING = M.ELEMENT_GAP / 2 - SettingsSection.ITEM_SPACING_V2 / 2f;

        public const float CONTENT_RIGHT = 10 * M.U;

        private readonly Container content;
        private readonly Box hoverBackground;
        private readonly DefaultIndicator indicator;
        private readonly Box sectionLine;
        private readonly OsuTextFlowContainer noteText;

        private IBindable<SettingsNote.Data?>? noteCopy;
        private bool? lastDisabled;

        protected StableSettingsItem()
        {
            RelativeSizeAxes = Axes.X;
            AutoSizeAxes = Axes.Y;

            InternalChildren = new Drawable[]
            {
                hoverBackground = new Box
                {
                    RelativeSizeAxes = Axes.X,
                    Colour = M.HOVER_COLOUR,
                    Alpha = 0,
                    BypassAutoSizeAxes = Axes.Both,
                },
                sectionLine = new Box
                {
                    X = M.SECTION_LINE_X,
                    Width = M.SECTION_LINE_WIDTH,
                    Colour = M.SECTION_LINE_COLOUR,
                    Blending = BlendingParameters.Additive,
                    BypassAutoSizeAxes = Axes.Both,
                },
                indicator = new DefaultIndicator
                {
                    X = M.INDICATOR_X,
                    Width = M.INDICATOR_WIDTH,
                    Alpha = 0,
                    Action = ApplyDefault,
                    BypassAutoSizeAxes = Axes.Both,
                },
                new FillFlowContainer
                {
                    RelativeSizeAxes = Axes.X,
                    AutoSizeAxes = Axes.Y,
                    Direction = FillDirection.Vertical,
                    Padding = new MarginPadding { Left = M.ELEMENT_X, Right = CONTENT_RIGHT, Vertical = ROW_PADDING },
                    Spacing = new osuTK.Vector2(0, M.ELEMENT_GAP / 2),
                    Children = new Drawable[]
                    {
                        content = new Container
                        {
                            RelativeSizeAxes = Axes.X,
                            AutoSizeAxes = Axes.Y,
                        },
                        noteText = new OsuTextFlowContainer(s => s.Font = M.Font(M.LABEL_FONT_SIZE))
                        {
                            RelativeSizeAxes = Axes.X,
                            AutoSizeAxes = Axes.Y,
                            Alpha = 0,
                        },
                    },
                },
            };
        }

        protected virtual bool IsDefault => true;

        protected virtual bool IsDisabled => false;

        protected virtual bool ShowRevertToDefaultButton => false;

        protected virtual void ApplyDefault()
        {
        }

        protected virtual IBindable<SettingsNote.Data?>? NoteBindable => null;

        /// <summary>
        /// Creates the control itself. Called once during load. Return <c>null</c> for an element that only shows its note.
        /// </summary>
        protected abstract Drawable? CreateContent();

        /// <summary>
        /// Invoked when the row is clicked outside of an input-handling control.
        /// </summary>
        protected virtual void OnRowClicked()
        {
        }

        public virtual void OnMatchingFilterChanged(bool matching)
        {
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            var control = CreateContent();

            if (control != null)
                content.Child = control;
            else
                content.Hide();
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            if (NoteBindable != null)
            {
                noteCopy = NoteBindable.GetBoundCopy();
                noteCopy.BindValueChanged(note => updateNote(note.NewValue), true);
            }

            updateState();
            FinishTransforms(true);
        }

        protected override void Update()
        {
            base.Update();

            const float item_spacing = SettingsSection.ITEM_SPACING_V2;

            hoverBackground.Y = indicator.Y = -item_spacing / 2;
            hoverBackground.Height = indicator.Height = DrawHeight + item_spacing;

            // the guide line covers the gap below as well, so consecutive elements form one continuous line.
            sectionLine.Height = DrawHeight + item_spacing;

            updateState();
        }

        private void updateState()
        {
            bool disabled = IsDisabled;
            bool showIndicator = ShowRevertToDefaultButton && !disabled && !IsDefault;

            indicator.FadeTo(showIndicator ? 1 : 0, 100);

            if (disabled == lastDisabled)
                return;

            lastDisabled = disabled;
            content.FadeColour(disabled ? StableSettingsColours.DISABLED : Color4.White, 200, Easing.OutQuint);
        }

        private void updateNote(SettingsNote.Data? note)
        {
            noteText.Clear();

            if (note == null)
            {
                noteText.Hide();
                return;
            }

            noteText.AddText(note.Text);
            noteText.Colour = note.Type switch
            {
                SettingsNote.Type.Critical => StableSettingsColours.CRITICAL_TEXT,
                SettingsNote.Type.Warning => M.WARNING_TEXT_COLOUR,
                _ => Color4.White,
            };
            noteText.Show();
        }

        protected override bool OnHover(HoverEvent e)
        {
            hoverBackground.FadeTo(M.HOVER_ALPHA, M.HOVER_DURATION, Easing.OutQuint);
            return base.OnHover(e);
        }

        protected override void OnHoverLost(HoverLostEvent e)
        {
            hoverBackground.FadeOut(M.HOVER_DURATION, Easing.OutQuint);
            base.OnHoverLost(e);
        }

        protected override bool OnClick(ClickEvent e)
        {
            if (IsDisabled)
                return false;

            OnRowClicked();
            return true;
        }

        public virtual LocalisableString TooltipContent => default;

        public ITooltip<LocalisableString> GetCustomTooltip() => new StableTooltip();

        public virtual IEnumerable<LocalisableString> FilterTerms => Array.Empty<LocalisableString>();

        protected override void Dispose(bool isDisposing)
        {
            base.Dispose(isDisposing);
            noteCopy?.UnbindAll();
        }

        /// <summary>
        /// An additive yellow gradient beside modified options. Clicking it restores the default.
        /// </summary>
        public partial class DefaultIndicator : OsuClickableContainer, IHasCustomTooltip<LocalisableString>
        {
            public LocalisableString TooltipContent => CommonStrings.RevertToDefault;

            public ITooltip<LocalisableString> GetCustomTooltip() => new StableTooltip();

            public DefaultIndicator()
            {
                Child = new Box
                {
                    RelativeSizeAxes = Axes.Both,
                    Blending = BlendingParameters.Additive,
                    Colour = ColourInfo.GradientHorizontal(M.INDICATOR_COLOUR, M.INDICATOR_COLOUR.Opacity(5 / 255f)),
                };
            }
        }
    }

    public abstract partial class StableSettingsControlItem : StableSettingsItem
    {
        protected readonly SettingsItemV2 Item;

        protected StableSettingsControlItem(SettingsItemV2 item)
        {
            Item = item;
        }

        protected override bool IsDefault => Item.Control.IsDefault;

        protected override bool IsDisabled => Item.Control.IsDisabled;

        protected override bool ShowRevertToDefaultButton => Item.ShowRevertToDefaultButton;

        protected override void ApplyDefault() => Item.ApplyDefault();

        protected override IBindable<SettingsNote.Data?> NoteBindable => Item.Note;

        protected void NotifySettingChanged() => Item.NotifySettingChanged();

        protected virtual IEnumerable<LocalisableString> GetControlFilterTerms() => Item.Control.FilterTerms;

        public override IEnumerable<LocalisableString> FilterTerms
        {
            get
            {
                foreach (var term in GetControlFilterTerms())
                    yield return term;

                if (TooltipContent != default)
                    yield return TooltipContent;

                foreach (string keyword in Item.Keywords)
                    yield return keyword;

                if (Item.Note.Value is SettingsNote.Data note && note.Text != default)
                    yield return note.Text;

                if (Item.HasClassicDefault)
                    yield return SettingsItemV2.CLASSIC_DEFAULT_SEARCH_TERM;
            }
        }
    }
}
