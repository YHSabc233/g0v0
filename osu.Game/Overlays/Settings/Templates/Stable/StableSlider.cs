// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Numerics;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Localisation;
using osu.Game.Graphics.Sprites;
using osu.Game.Graphics.UserInterfaceV2;
using M = osu.Game.Overlays.Settings.Templates.Stable.StableOptionsMetrics;

namespace osu.Game.Overlays.Settings.Templates.Stable
{
    /// <summary>
    /// The value is only shown in the tooltip.
    /// </summary>
    public partial class StableSlider<T> : StableSettingsControlItem
        where T : struct, INumber<T>, IMinMaxValue<T>
    {
        private readonly FormSliderBar<T> control;
        private readonly BindableNumber<T> currentCopy;
        private readonly IBindable<bool> transferValueOnCommitCopy;
        private readonly IBindable<LocalisableString> captionCopy;
        private readonly BindableNumber<T> barCurrent = new BindableNumber<T>();
        private readonly StableSliderBar<T> bar;

        private bool updatingFromControl;

        public StableSlider(SettingsItemV2 item, FormSliderBar<T> control)
            : base(item)
        {
            this.control = control;

            currentCopy = control.CurrentNumber.GetBoundCopy();
            transferValueOnCommitCopy = control.TransferValueOnCommitBindable.GetBoundCopy();
            captionCopy = control.CaptionBindable.GetBoundCopy();

            // Populate numeric bounds, value, and default before applying Disabled so SliderBar<T>.Current
            // never attempts to set CurrentNumber.Default or clamp CurrentNumber.Value while Disabled is true.
            barCurrent.Precision = currentCopy.Precision;
            barCurrent.MinValue = currentCopy.MinValue;
            barCurrent.MaxValue = currentCopy.MaxValue;
            barCurrent.Value = currentCopy.Value;
            barCurrent.Default = currentCopy.Default;

            // like FormSliderBar, the framework slider is created and bound in the constructor so that range changes
            // always reach it, even if this item is unloaded before LoadComplete.
            bar = new StableSliderBar<T>(v => control.TooltipFormat(v))
            {
                RelativeSizeAxes = Axes.Both,
                Current = barCurrent,
            };

            barCurrent.Disabled = currentCopy.Disabled;

            barCurrent.ValueChanged += e =>
            {
                if (!updatingFromControl)
                    currentCopy.Value = e.NewValue;
            };

            currentCopy.ValueChanged += e =>
            {
                applyFromControl(() => barCurrent.Value = e.NewValue);
                NotifySettingChanged();
            };
            currentCopy.MinValueChanged += v => applyFromControl(() =>
            {
                barCurrent.MinValue = v;
                barCurrent.Value = currentCopy.Value;
            });
            currentCopy.MaxValueChanged += v => applyFromControl(() =>
            {
                barCurrent.MaxValue = v;
                barCurrent.Value = currentCopy.Value;
            });
            currentCopy.PrecisionChanged += v => applyFromControl(() =>
            {
                barCurrent.Precision = v;
                barCurrent.Value = currentCopy.Value;
            });
            currentCopy.DefaultChanged += e => applyFromControl(() => barCurrent.Default = e.NewValue);
            currentCopy.DisabledChanged += disabled =>
            {
                if (disabled)
                    applyFromControl(() => barCurrent.Value = currentCopy.Value);

                barCurrent.Disabled = disabled;
            };

            transferValueOnCommitCopy.BindValueChanged(v => bar.TransferValueOnCommit = v.NewValue, true);

            if (control.KeyboardStep > 0)
                bar.KeyboardStep = control.KeyboardStep;
        }

        public override LocalisableString TooltipContent => control.HintText;

        private void applyFromControl(Action action)
        {
            updatingFromControl = true;
            bool wasDisabled = barCurrent.Disabled;
            barCurrent.Disabled = false;

            try
            {
                action();
            }
            finally
            {
                barCurrent.Disabled = wasDisabled;
                updatingFromControl = false;
            }
        }

        protected override void Dispose(bool isDisposing)
        {
            barCurrent.UnbindAll();
            currentCopy.UnbindAll();
            transferValueOnCommitCopy.UnbindAll();
            captionCopy.UnbindAll();
            base.Dispose(isDisposing);
        }

        protected override Drawable CreateContent() => new GridContainer
        {
            RelativeSizeAxes = Axes.X,
            AutoSizeAxes = Axes.Y,
            ColumnDimensions = new[]
            {
                new Dimension(GridSizeMode.AutoSize, maxSize: 200),
                new Dimension(GridSizeMode.Absolute, M.SLIDER_LABEL_GAP),
                new Dimension(),
            },
            RowDimensions = new[] { new Dimension(GridSizeMode.AutoSize) },
            Content = new[]
            {
                new Drawable[]
                {
                    new TruncatingSpriteText
                    {
                        Text = control.Caption,
                        Font = M.Font(M.LABEL_FONT_SIZE),
                        MaxWidth = 200,
                    }.With(t => captionCopy.BindValueChanged(c => t.Text = c.NewValue, true)),
                    Empty(),
                    bar,
                },
            },
        };
    }
}
