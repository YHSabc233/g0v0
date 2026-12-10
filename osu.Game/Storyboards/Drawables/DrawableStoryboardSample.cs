// Copyright (c) ppy Pty Ltd <contact@ppy.sh> & GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE & LICENCE-OSU file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Game.Rulesets.Mods;
using osu.Game.Skinning;

namespace osu.Game.Storyboards.Drawables
{
    public partial class DrawableStoryboardSample : PausableSkinnableSound
    {
        private readonly StoryboardSampleInfo sampleInfo;

        public override bool RemoveWhenNotAlive => false;

        public DrawableStoryboardSample(StoryboardSampleInfo sampleInfo)
            : base(sampleInfo)
        {
            this.sampleInfo = sampleInfo;
            LifetimeStart = double.MinValue;
        }

        [Resolved]
        private IReadOnlyList<Mod>? mods { get; set; }

        protected override void SkinChanged(ISkinSource skin)
        {
            base.SkinChanged(skin);

            if (mods != null)
            {
                foreach (var mod in mods.OfType<IApplicableToSample>())
                {
                    foreach (var sample in DrawableSamples)
                        mod.ApplyToSample(sample);
                }
            }

            if (RequestedPlaying)
                Stop();
        }

        protected override void SamplePlaybackDisabledChanged(ValueChangedEvent<bool> disabled)
        {
            if (!RequestedPlaying) return;

            if (!Looping && disabled.NewValue)
            {
                // the default behaviour for sample disabling is to allow one-shot samples to play out.
                // storyboards regularly have long running samples that can cause this behaviour to lead to unintended results.
                // for this reason, we immediately stop such samples.
                Stop();
            }

            base.SamplePlaybackDisabledChanged(disabled);
        }

        /// <summary>
        /// The position of the active audio, in milliseconds relative to the storyboard event.
        /// </summary>
        public double CurrentPlaybackTime => PlaybackPosition;

        protected override void Update()
        {
            base.Update();

            double position = Time.Current - sampleInfo.StartTime;

            if (position < 0 || (Length > 0 && position >= Length) || Time.Elapsed < 0 || IsSamplePlaybackDisabled)
            {
                if (RequestedPlaying)
                    Stop();
                return;
            }

            // Virtual or missing samples have no known interval to seek into.
            if (Length <= 0 && !RequestedPlaying && position >= 100)
                return;

            // These are timeline clips, rather than fire-and-forget events. Starting inside a clip,
            // resuming after a pause, or seeking within it must restore the corresponding audio position.
            // Allow normal audio buffering drift, without seeking on every update frame.
            if (!RequestedPlaying || (Length > 0 && Math.Abs(CurrentPlaybackTime - position) > 100))
            {
                Stop();
                Play(position);
            }
        }
    }
}
