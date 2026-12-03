using DevTools.Testing;
using ilyvion.LoadingProgress.StartupImpact;

namespace ilyvion.LoadingProgress.Tests;

[TestFixture(TestType.MainMenu)]
internal sealed class PauseTrackerTests
{
    // A player who switched to another window while the game loaded: the game stopped between
    // two frames until they came back, and that wait is theirs, not the startup's.
    [Test]
    public static void AWaitInTheBackgroundIsAPause() =>
        Expect.AreApproximatelyEqual(
            600000f,
            PauseTracker.PauseIn(1000f, 601000f, unfocusedSinceFrameEnd: true, false)
        );

    [Test]
    public static void AWaitWithTheGameInFrontIsNoPause() =>
        Expect.AreApproximatelyEqual(
            0f,
            PauseTracker.PauseIn(1000f, 601000f, unfocusedSinceFrameEnd: false, false)
        );

    // With 'Run in background' on the game never stops, so a long wait is something else.
    [Test]
    public static void AGameThatRunsInTheBackgroundIsNeverPaused() =>
        Expect.AreApproximatelyEqual(
            0f,
            PauseTracker.PauseIn(1000f, 601000f, unfocusedSinceFrameEnd: true, true)
        );

    [Test]
    public static void AnOrdinaryFrameIsNoPause() =>
        Expect.AreApproximatelyEqual(
            0f,
            PauseTracker.PauseIn(1000f, 1016f, unfocusedSinceFrameEnd: true, false)
        );

    [Test]
    public static void NothingIsPausedBeforeAFrameHasEnded() =>
        Expect.AreApproximatelyEqual(
            0f,
            PauseTracker.PauseIn(-1f, 601000f, unfocusedSinceFrameEnd: true, false)
        );

    // The game has focus both when the frame ends and when the next begins, so only the focus
    // changes in between tell of the pause.
    [Test]
    public static void FocusLostAndRegainedBetweenFramesIsAPause()
    {
        var pauses = new PauseTracker();
        pauses.FrameEnded(1000f, isFocused: true);
        pauses.FocusChanged(false);
        pauses.FocusChanged(true);

        Expect.AreApproximatelyEqual(5000f, pauses.FrameStarted(6000f, runInBackground: false));
        Expect.AreApproximatelyEqual(5000f, pauses.TotalMs);
    }

    [Test]
    public static void AFrameThatEndsInTheBackgroundStartsAPause()
    {
        var pauses = new PauseTracker();
        pauses.FrameEnded(1000f, isFocused: false);
        pauses.FocusChanged(true);

        Expect.AreApproximatelyEqual(5000f, pauses.FrameStarted(6000f, runInBackground: false));
    }

    [Test]
    public static void ASlowFrameAfterFocusReturnsIsNoPause()
    {
        var pauses = new PauseTracker();
        pauses.FrameEnded(1000f, isFocused: true);
        pauses.FocusChanged(false);
        pauses.FocusChanged(true);
        _ = pauses.FrameStarted(6000f, runInBackground: false);
        pauses.FrameEnded(6016f, isFocused: true);

        Expect.AreApproximatelyEqual(0f, pauses.FrameStarted(9000f, runInBackground: false));
        Expect.AreApproximatelyEqual(5000f, pauses.TotalMs);
    }

    [Test]
    public static void BeingToldTheGameStillHasFocusIsNoPause()
    {
        var pauses = new PauseTracker();
        pauses.FrameEnded(1000f, isFocused: true);
        pauses.FocusChanged(true);

        Expect.AreApproximatelyEqual(0f, pauses.FrameStarted(6000f, runInBackground: false));
    }

    [Test]
    public static void SeparatePausesAddUp()
    {
        var pauses = new PauseTracker();
        pauses.FrameEnded(1000f, isFocused: false);
        _ = pauses.FrameStarted(6000f, runInBackground: false);
        pauses.FrameEnded(6016f, isFocused: true);
        pauses.FocusChanged(false);

        Expect.AreApproximatelyEqual(2000f, pauses.FrameStarted(8016f, runInBackground: false));
        Expect.AreApproximatelyEqual(7000f, pauses.TotalMs);
    }
}
