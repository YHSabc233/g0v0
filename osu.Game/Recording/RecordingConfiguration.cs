// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using osu.Framework.Graphics.Video;
using osu.Framework.Platform;
using osu.Game.Configuration;

namespace osu.Game.Recording
{
    public static class RecordingConfiguration
    {
        private const int max_width = 3840;
        private const int max_height = 2160;
        private const int fallback_width = 1920;
        private const int fallback_height = 1080;

        /// <summary>
        /// Capture on the update thread before starting asynchronous recording work.
        /// </summary>
        public static VideoRecordingOptions Snapshot(OsuConfigManager config, GameHost? host = null)
        {
            (int width, int height) = resolveSize(host);

            return new VideoRecordingOptions(
                (int)config.Get<RecordingFrameRate>(OsuSetting.RecordingFrameRate),
                checked(config.Get<int>(OsuSetting.RecordingBitrate) * 1000000),
                (int)config.Get<RecordingEncoderProfile>(OsuSetting.RecordingEncoderProfile),
                width,
                height);
        }

        private static (int width, int height) resolveSize(GameHost? host)
        {
            var size = host?.Window?.ClientSize;
            if (size == null || size.Value.Width < 2 || size.Value.Height < 2)
                return (fallback_width, fallback_height);

            int width = size.Value.Width;
            int height = size.Value.Height;

            if (width > max_width || height > max_height)
            {
                double scale = Math.Min((double)max_width / width, (double)max_height / height);
                width = (int)Math.Floor(width * scale);
                height = (int)Math.Floor(height * scale);
            }

            width = Math.Max(2, width & ~1);
            height = Math.Max(2, height & ~1);

            return (width, height);
        }
    }
}
