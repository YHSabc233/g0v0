// Copyright (c) ppy Pty Ltd <contact@ppy.sh> & GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE & LICENCE-OSU file in the repository root for full licence text.

using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.UserInterface;
using osu.Framework.Localisation;
using osu.Game.Graphics.UserInterfaceV2;
using osu.Game.Localisation;
using osu.Game.Overlays.Settings;
using osu.Game.Rulesets.Osu.Configuration;
using osu.Game.Rulesets.UI;
using osu.Game.Rulesets.Osu.Skinning.Default;

namespace osu.Game.Rulesets.Osu.UI
{
    public partial class OsuSettingsSubsection : RulesetSettingsSubsection
    {
        public OsuSettingsSubsection(Ruleset ruleset)
            : base(ruleset)
        {
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            var config = (OsuRulesetConfigManager)Config;

            var viewportMode = config.GetBindable<SliderViewportMode>(OsuRulesetSetting.SliderViewportMode);
            var customSize = config.GetBindable<string>(OsuRulesetSetting.SliderViewportCustomSize);
            var customTextBox = new FormTextBox
            {
                Caption = RulesetSettingsStrings.SliderViewportCustomSize,
                HintText = RulesetSettingsStrings.SliderViewportCustomSizeDescription,
                PlaceholderText = "1920x1080",
                Current = customSize,
                LengthLimit = 32,
            };
            customTextBox.OnCommit += (_, _) =>
            {
                if (LegacySliderViewport.TryParseSize(customSize.Value, out var size))
                    customSize.Value = $"{(int)size.X}x{(int)size.Y}";
            };
            var customItem = new SettingsItemV2(customTextBox);
            viewportMode.BindValueChanged(v => customItem.CanBeShown.Value = v.NewValue == SliderViewportMode.Custom, true);
            customSize.BindValueChanged(v => customItem.Note.Value = LegacySliderViewport.TryParseSize(v.NewValue, out _)
                ? null
                : new SettingsNote.Data(RulesetSettingsStrings.SliderViewportCustomSizeDescription, SettingsNote.Type.Warning), true);

            Children = new Drawable[]
            {
                new SettingsItemV2(new FormCheckBox
                {
                    Caption = RulesetSettingsStrings.SnakingInSliders,
                    Current = config.GetBindable<bool>(OsuRulesetSetting.SnakingInSliders)
                }),
                new SettingsItemV2(new FormCheckBox
                {
                    Caption = RulesetSettingsStrings.SnakingOutSliders,
                    Current = config.GetBindable<bool>(OsuRulesetSetting.SnakingOutSliders),
                })
                {
                    ApplyClassicDefault = c => ((IHasCurrentValue<bool>)c).Current.Value = false,
                },
                new SettingsItemV2(new FormCheckBox
                {
                    Caption = RulesetSettingsStrings.NegativeSpinnersInterruptSnaking,
                    HintText = RulesetSettingsStrings.NegativeSpinnersInterruptSnakingDescription,
                    Current = config.GetBindable<bool>(OsuRulesetSetting.NegativeSpinnersInterruptSnaking),
                })
                {
                    ApplyClassicDefault = c => ((IHasCurrentValue<bool>)c).Current.Value = true,
                },
                new SettingsItemV2(new FormCheckBox
                {
                    Caption = RulesetSettingsStrings.LegacyHoldsAsSpinners,
                    HintText = RulesetSettingsStrings.LegacyHoldsAsSpinnersDescription,
                    Current = config.GetBindable<bool>(OsuRulesetSetting.LegacyHoldsAsSpinners),
                }),
                new SettingsItemV2(new FormCheckBox
                {
                    Caption = RulesetSettingsStrings.HitAnimations,
                    HintText = RulesetSettingsStrings.HitAnimationsOsuTooltip,
                    Current = config.GetBindable<bool>(OsuRulesetSetting.HitAnimations)
                }),
                new SettingsItemV2(new FormCheckBox
                {
                    Caption = RulesetSettingsStrings.CursorTrail,
                    Current = config.GetBindable<bool>(OsuRulesetSetting.ShowCursorTrail)
                }),
                new SettingsItemV2(new FormCheckBox
                {
                    Caption = RulesetSettingsStrings.CursorRipples,
                    Current = config.GetBindable<bool>(OsuRulesetSetting.ShowCursorRipples)
                }),
                new SettingsItemV2(new FormEnumDropdown<PlayfieldBorderStyle>
                {
                    Caption = RulesetSettingsStrings.PlayfieldBorderStyle,
                    Current = config.GetBindable<PlayfieldBorderStyle>(OsuRulesetSetting.PlayfieldBorderStyle),
                }),
                new SettingsItemV2(new FormCheckBox
                {
                    Caption = RulesetSettingsStrings.KeepOverlapCirclesVisible,
                    HintText = RulesetSettingsStrings.KeepOverlapCirclesVisibleDescription,
                    Current = config.GetBindable<bool>(OsuRulesetSetting.KeepOverlapCirclesVisible),
                }),
                new SettingsItemV2(new FormCheckBox
                {
                    Caption = RulesetSettingsStrings.ShowHiddenSliders,
                    HintText = RulesetSettingsStrings.ShowHiddenSlidersDescription,
                    Current = config.GetBindable<bool>(OsuRulesetSetting.ShowHiddenSliders),
                }),
                new SettingsItemV2(new FormCheckBox
                {
                    Caption = RulesetSettingsStrings.LegacySliderTickFading,
                    HintText = RulesetSettingsStrings.LegacySliderTickFadingDescription,
                    Current = config.GetBindable<bool>(OsuRulesetSetting.LegacySliderTickFading),
                }),
                new SettingsItemV2(new FormCheckBox
                {
                    Caption = RulesetSettingsStrings.LegacySliderTickVisibility,
                    HintText = RulesetSettingsStrings.LegacySliderTickVisibilityDescription,
                    Current = config.GetBindable<bool>(OsuRulesetSetting.LegacySliderTickVisibility),
                }),
                new SettingsItemV2(new FormCheckBox
                {
                    Caption = RulesetSettingsStrings.HiddenHitFeedback,
                    HintText = RulesetSettingsStrings.HiddenHitFeedbackDescription,
                    Current = config.GetBindable<bool>(OsuRulesetSetting.HiddenHitFeedback),
                }),
                new SettingsItemV2(new SliderViewportDropdown
                {
                    Caption = RulesetSettingsStrings.SliderViewportSize,
                    HintText = RulesetSettingsStrings.SliderViewportSizeDescription,
                    Current = viewportMode,
                    Items = new[] { SliderViewportMode.Default, SliderViewportMode.Custom },
                }),
                customItem,
                new SettingsItemV2(new FormCheckBox
                {
                    Caption = RulesetSettingsStrings.ShowSliderHeadJudgements,
                    HintText = RulesetSettingsStrings.ShowSliderHeadJudgementsDescription,
                    Current = config.GetBindable<bool>(OsuRulesetSetting.ShowSliderHeadJudgements),
                }),
            };
        }

        private partial class SliderViewportDropdown : FormDropdown<SliderViewportMode>
        {
            protected override LocalisableString GenerateItemText(SliderViewportMode mode) => mode switch
            {
                SliderViewportMode.Custom => RulesetSettingsStrings.SliderViewportCustom,
                _ => RulesetSettingsStrings.SliderViewportDefault,
            };
        }
    }
}
