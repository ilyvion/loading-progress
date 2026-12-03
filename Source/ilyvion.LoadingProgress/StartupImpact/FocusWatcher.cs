namespace ilyvion.LoadingProgress.StartupImpact;

/// <summary>
/// Tells <paramref name="onFocus"/> whether the game has focus, from <see cref="Start"/> until
/// <see cref="Stop"/>: on every pass of the engine's loop on 1.7, and when the focus changes on
/// earlier versions.
/// </summary>
/// <remarks>
/// The engine's focus hooks are only referenced from <see cref="Start"/> and <see cref="Stop"/>,
/// so a missing one fails when they are called rather than when their callers are compiled.
/// </remarks>
internal sealed class FocusWatcher(Action<bool> onFocus)
{
#if v1_7
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal void Start() => Waylith.EngineApplication.Instance.PrePollEvents += OnEngineLoopPass;

    [MethodImpl(MethodImplOptions.NoInlining)]
    internal void Stop() => Waylith.EngineApplication.Instance.PrePollEvents -= OnEngineLoopPass;

    // The engine has no focus event. This runs on every pass of its loop, including the passes
    // it idles through without a frame while in the background, and sees the focus the pass
    // before it found.
    private void OnEngineLoopPass(Waylith.EngineApplication _) =>
        onFocus(Waylith.EngineWindow.IsFocused);
#else
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal void Start() => Application.focusChanged += onFocus;

    [MethodImpl(MethodImplOptions.NoInlining)]
    internal void Stop() => Application.focusChanged -= onFocus;
#endif
}
