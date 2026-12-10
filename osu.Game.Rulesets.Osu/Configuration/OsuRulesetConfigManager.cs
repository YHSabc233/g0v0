// Copyright (c) ppy Pty Ltd <contact@ppy.sh> & GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE & LICENCE-OSU file in the repository root for full licence text.

using osu.Framework.Bindables;
using osu.Game.Configuration;
using osu.Game.Rulesets.Osu.Beatmaps;
using osu.Game.Rulesets.Configuration;
using osu.Game.Rulesets.UI;

namespace osu.Game.Rulesets.Osu.Configuration
{
    public class OsuRulesetConfigManager : RulesetConfigManager<OsuRulesetSetting>
    {
        // held so that the bound copy (and its callback) is not garbage collected; bindings are only weakly referenced.
        // ReSharper disable once PrivateFieldCanBeConvertedToLocalVariable
        private readonly IBindable<bool>? legacyHoldsAsSpinners;

        public OsuRulesetConfigManager(SettingsStore? settings, RulesetInfo ruleset, int? variant = null)
            : base(settings, ruleset, variant)
        {
            // Beatmap conversion has no access to configuration. Only the persisted configuration drives it,
            // so detached copies (such as replay export snapshots) never change the conversion of the running game.
            if (settings != null)
            {
                legacyHoldsAsSpinners = GetBindable<bool>(OsuRulesetSetting.LegacyHoldsAsSpinners);
                legacyHoldsAsSpinners.BindValueChanged(v => OsuBeatmapConverter.LegacyHoldsAsSpinners = v.NewValue, true);
            }
        }

        protected override void InitialiseDefaults()
        {
            base.InitialiseDefaults();
            SetDefault(OsuRulesetSetting.SnakingInSliders, true);
            SetDefault(OsuRulesetSetting.SnakingOutSliders, true);
            SetDefault(OsuRulesetSetting.HitAnimations, true);
            SetDefault(OsuRulesetSetting.ShowCursorTrail, true);
            SetDefault(OsuRulesetSetting.ShowCursorRipples, false);
            SetDefault(OsuRulesetSetting.PlayfieldBorderStyle, PlayfieldBorderStyle.None);
            SetDefault(OsuRulesetSetting.ShowSliderHeadJudgements, false);
            SetDefault(OsuRulesetSetting.KeepOverlapCirclesVisible, false);
            SetDefault(OsuRulesetSetting.ShowHiddenSliders, true);
            SetDefault(OsuRulesetSetting.LegacySliderTickFading, false);
            SetDefault(OsuRulesetSetting.LegacySliderTickVisibility, false);
            SetDefault(OsuRulesetSetting.HiddenHitFeedback, false);
            SetDefault(OsuRulesetSetting.SliderViewportSize, 0, 0, 65536);
            SetDefault(OsuRulesetSetting.SliderViewportMode, SliderViewportMode.Default);
            SetDefault(OsuRulesetSetting.SliderViewportCustomSize, "1920x1080");
            SetDefault(OsuRulesetSetting.LegacyHoldsAsSpinners, false);
            SetDefault(OsuRulesetSetting.NegativeSpinnersInterruptSnaking, false);

            SetDefault(OsuRulesetSetting.ReplayClickMarkersEnabled, false);
            SetDefault(OsuRulesetSetting.ReplayFrameMarkersEnabled, false);
            SetDefault(OsuRulesetSetting.ReplayCursorPathEnabled, false);
            SetDefault(OsuRulesetSetting.ReplayCursorHideEnabled, false);
            SetDefault(OsuRulesetSetting.ReplayAnalysisDisplayLength, 800);
        }
    }

    public enum OsuRulesetSetting
    {
        SnakingInSliders,
        SnakingOutSliders,
        HitAnimations,
        ShowCursorTrail,
        ShowCursorRipples,
        PlayfieldBorderStyle,
        ShowSliderHeadJudgements,

        // Replay
        ReplayClickMarkersEnabled,
        ReplayFrameMarkersEnabled,
        ReplayCursorPathEnabled,
        ReplayCursorHideEnabled,
        ReplayAnalysisDisplayLength,
        KeepOverlapCirclesVisible,
        ShowHiddenSliders,
        SliderViewportSize,
        LegacySliderTickFading,
        LegacySliderTickVisibility,
        HiddenHitFeedback,
        SliderViewportMode,
        SliderViewportCustomSize,
        LegacyHoldsAsSpinners,
        NegativeSpinnersInterruptSnaking,
    }
}
