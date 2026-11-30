// Copyright (c) ppy Pty Ltd <contact@ppy.sh> & GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE & LICENCE-OSU file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Input.Events;
using osu.Framework.Localisation;
using osu.Game.Graphics.UserInterfaceV2;
using osu.Game.Overlays.Settings.Templates;
using osuTK;
using osuTK.Graphics;

namespace osu.Game.Overlays.Settings
{
    public partial class SettingsButtonV2 : RoundedButton, IConditionalFilterable
    {
        protected virtual bool IsDangerous => false;

        protected bool HasCustomTemplate => templateDrawable != null;

        private readonly Bindable<LocalisableString> textBindable = new Bindable<LocalisableString>();

        internal IBindable<LocalisableString> TextBindable => textBindable;

        internal Color4? CustomBackgroundColour => customBackgroundColour;

        internal bool IsDangerousButton => IsDangerous;

        private Color4? customBackgroundColour;
        private Drawable? templateDrawable;

        public SettingsButtonV2()
        {
            RelativeSizeAxes = Axes.X;
            Padding = SettingsPanel.CONTENT_PADDING;
        }

        public override LocalisableString Text
        {
            get => base.Text;
            set
            {
                base.Text = value;
                textBindable.Value = value;
            }
        }

        public override Color4 BackgroundColour
        {
            get => base.BackgroundColour;
            set
            {
                customBackgroundColour = value;
                base.BackgroundColour = value;
            }
        }

        [BackgroundDependencyLoader(true)]
        private void load(ISettingsTemplate? template)
        {
            templateDrawable = template?.CreateButtonTemplate(this);

            if (templateDrawable == null)
                return;

            DisableDefaultHoverClickSounds();
            Content.Alpha = 0;
            Padding = default;
            AutoSizeAxes = Axes.Y;

            AddInternal(templateDrawable);
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            if (templateDrawable != null)
            {
                AutoSizeAxes = Axes.Y;
                Padding = default;
                Content.Alpha = 0;
            }
        }

        internal void InvokeAction()
        {
            if (Enabled.Value)
                Action?.Invoke();
        }

        protected override bool FadeColourOnDisabled => templateDrawable == null;

        public override bool ReceivePositionalInputAt(Vector2 screenSpacePos)
            => templateDrawable != null ? templateDrawable.ReceivePositionalInputAt(screenSpacePos) : base.ReceivePositionalInputAt(screenSpacePos);

        protected override bool OnHover(HoverEvent e)
            => templateDrawable != null ? false : base.OnHover(e);

        protected override void OnHoverLost(HoverLostEvent e)
        {
            if (templateDrawable == null)
                base.OnHoverLost(e);
        }

        protected override bool OnClick(ClickEvent e)
        {
            if (templateDrawable != null)
            {
                InvokeAction();
                return true;
            }

            return base.OnClick(e);
        }

        protected override bool OnMouseDown(MouseDownEvent e)
            => templateDrawable != null ? false : base.OnMouseDown(e);

        protected override void OnMouseUp(MouseUpEvent e)
        {
            if (templateDrawable == null)
                base.OnMouseUp(e);
        }

        public IEnumerable<string> Keywords { get; set; } = Array.Empty<string>();

        public BindableBool CanBeShown { get; } = new BindableBool(true);
        IBindable<bool> IConditionalFilterable.CanBeShown => CanBeShown;

        public override IEnumerable<LocalisableString> FilterTerms
        {
            get
            {
                if (TooltipText != default)
                    yield return TooltipText;

                foreach (string s in Keywords)
                    yield return s;

                foreach (LocalisableString s in base.FilterTerms)
                    yield return s;
            }
        }
    }
}
