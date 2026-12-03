using DevTools.Testing;
using ilyvion.LoadingProgress.StartupImpact;

namespace ilyvion.LoadingProgress.Tests;

// These use the engine's real focus hooks, so they fail if the game no longer has them.
[TestFixture(TestType.MainMenu)]
internal sealed class FocusWatcherTests
{
#if v1_7
    private const int FramesToWatch = 5;

    [Test]
    public static IEnumerator TheEngineReportsFocusFromStartUntilStop()
    {
        var reports = 0;
        var watcher = new FocusWatcher(_ => reports++);

        watcher.Start();
        try
        {
            var lastFrame = Time.frameCount + FramesToWatch;
            while (Time.frameCount < lastFrame)
            {
                yield return null;
            }
        }
        finally
        {
            watcher.Stop();
        }
        Expect.GreaterThan(reports, 0);

        var reportsWhenStopped = reports;
        var lastFrameAfterStop = Time.frameCount + FramesToWatch;
        while (Time.frameCount < lastFrameAfterStop)
        {
            yield return null;
        }
        Expect.AreEqual(reportsWhenStopped, reports);
    }
#else
    // The engine only reports a change of focus, which a test can't bring about.
    [Test]
    public static void TheEngineHasTheFocusHooks()
    {
        var watcher = new FocusWatcher(_ => { });

        Expect.DoesNotThrow(watcher.Start);
        Expect.DoesNotThrow(watcher.Stop);
    }
#endif
}
