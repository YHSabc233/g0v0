// Copyright (c) ppy Pty Ltd <contact@ppy.sh> & GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE & LICENCE-OSU file in the repository root for full licence text.

using System;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Game.Scoring;
using osu.Game.Screens.Footer;

namespace osu.Game.Screens.RankingV2
{
    public enum ResultsV2OverlayMode
    {
        None,
        Ranking,
        MoreStatistics,
        Catalogue,
        OnlineRanking,
    }

    /// <summary>
    /// The results screen as seen by the components that present it: the scores being shown, and what can be done with them.
    /// </summary>
    [Cached]
    public interface IResultsScreenV2
    {
        Bindable<ScreenFooterContent?> FooterContent { get; }

        /// <summary>
        /// The score the screen was opened for, if any.
        /// </summary>
        ScoreInfo? PlayedScore => null;

        /// <summary>
        /// Whether <see cref="PlayedScore"/> is the local user's play (enables elements like their ranking).
        /// </summary>
        bool IsLocalPlay => false;

        /// <summary>
        /// Whether <see cref="PlayedScore"/> should play its full entrance flair (sound and animation).
        /// </summary>
        bool ShowFlair => false;

        /// <summary>
        /// The score currently presented. Change it with <see cref="SelectScore"/>.
        /// </summary>
        IBindable<ScoreInfo?> SelectedScore { get; }

        /// <summary>
        /// Every score known to the screen, including <see cref="PlayedScore"/>, in the order they arrived.
        /// </summary>
        IBindableList<ScoreInfo> Scores => new BindableList<ScoreInfo>();

        IBindable<bool> AllowRetry => new BindableBool();

        IBindable<bool> AllowWatchingReplay => new BindableBool(true);

        IBindable<bool> IsPersonalBest => new BindableBool();

        /// <summary>
        /// The pre-play personal best by PP on this beatmap, or <c>null</c> when no reliable baseline is available.
        /// </summary>
        IBindable<ScoreInfo?> ComparisonScore => new Bindable<ScoreInfo?>();

        IBindable<bool> HasOnlineRanking => new BindableBool();

        IBindable<ResultsV2OverlayMode> ActiveOverlay => new Bindable<ResultsV2OverlayMode>();

        /// <summary>
        /// Invoked when the position of a score already in <see cref="Scores"/> changes.
        /// </summary>
        // ReSharper disable ValueParameterNotUsed (no-op defaults for implementations that never raise these)
        event Action<ScoreInfo>? ScorePositionChanged
        {
            add { }
            remove { }
        }

        /// <summary>
        /// Invoked each time a fetch of scores finishes, whether it found any or not.
        /// </summary>
        event Action? ScoresFetched
        {
            add { }
            remove { }
        }
        // ReSharper restore ValueParameterNotUsed

        void SelectScore(ScoreInfo score)
        {
        }

        /// <summary>
        /// Fetches the next page of scores.
        /// </summary>
        void RequestMoreScores(int direction)
        {
        }

        /// <summary>
        /// Dims the background further while a detailed view covers the screen, or restores it.
        /// </summary>
        void SetBackgroundDimmed(bool dimmed)
        {
        }

        /// <summary>
        /// Goes back one step (closing whatever is open first), leaving the screen once nothing is left to close.
        /// </summary>
        void Back()
        {
        }

        /// <summary>
        /// Retries the beatmap, optionally as a quick retry (skipping the gameplay loading sequence).
        /// </summary>
        void Retry(bool quick = false)
        {
        }

        void WatchReplay()
        {
        }

        void ToggleOverlay(ResultsV2OverlayMode mode)
        {
        }

        bool ProgressAnimation() => true;
    }

    /// <summary>
    /// A block of the results screen that has its own detailed view, opened by the select key and closed by back.
    /// </summary>
    public interface IResultsDisplay
    {
        /// <summary>
        /// Handles the select key.
        /// </summary>
        /// <returns>Whether it was handled.</returns>
        bool OnSelect();

        /// <summary>
        /// Closes the detailed view if one is open.
        /// </summary>
        /// <returns>Whether something was closed.</returns>
        bool OnBack();
    }
}
