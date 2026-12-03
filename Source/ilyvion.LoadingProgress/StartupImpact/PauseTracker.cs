namespace ilyvion.LoadingProgress.StartupImpact;

/// <summary>
/// Adds up the time the game sits paused in the background between frames, from when each frame
/// ends and begins and the focus changes in between.
/// </summary>
internal sealed class PauseTracker
{
    private float _frameEndMs = -1f;
    private bool _unfocusedSinceFrameEnd;

    /// <summary>
    /// The time the game has sat paused so far.
    /// </summary>
    internal float TotalMs { get; private set; }

    internal void FrameEnded(float nowMs, bool isFocused)
    {
        _frameEndMs = nowMs;
        _unfocusedSinceFrameEnd = !isFocused;
    }

    internal void FocusChanged(bool focused)
    {
        if (!focused)
        {
            _unfocusedSinceFrameEnd = true;
        }
    }

    /// <summary>
    /// Adds the pause before the frame whose long-event work begins at <paramref name="nowMs"/>
    /// to <see cref="TotalMs"/>, and returns it; 0 when there was none.
    /// </summary>
    internal float FrameStarted(float nowMs, bool runInBackground)
    {
        var paused = PauseIn(_frameEndMs, nowMs, _unfocusedSinceFrameEnd, runInBackground);
        TotalMs += paused;
        return paused;
    }

    /// <summary>
    /// How much of the wait from the end of the last frame to <paramref name="frameStartMs"/>,
    /// where this frame's long-event work begins, the game sat paused: all of it when the wait
    /// was longer than a frame, the game was in the background at some point since that frame
    /// ended, and it does not run there; else none.
    /// </summary>
    internal static float PauseIn(
        float frameEndMs,
        float frameStartMs,
        bool unfocusedSinceFrameEnd,
        bool runInBackground
    )
    {
        if (frameEndMs < 0f || !unfocusedSinceFrameEnd || runInBackground)
        {
            return 0f;
        }

        var waitMs = frameStartMs - frameEndMs;
        return waitMs > PostLoadTracker.QuickFrameMs ? waitMs : 0f;
    }
}
