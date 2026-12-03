using DevTools.Testing;

namespace ilyvion.LoadingProgress.Tests;

[TestFixture(TestType.MainMenu)]
internal sealed class DeepProfilerNullLabelTests
{
    private const string NullLabelWarning = "called DeepProfiler.Start without a label";

    private int _firstCallerWarnings;
    private int _secondCallerWarnings;

    [SetUp]
    public void SetUp()
    {
        ForgetCallers();
        _firstCallerWarnings = TimesWarnedAbout(nameof(FirstCaller));
        _secondCallerWarnings = TimesWarnedAbout(nameof(SecondCaller));
    }

    [TearDown]
    public static void TearDown() => ForgetCallers();

    // A mod can do this every frame, so a warning for each call floods the log.
    [Test]
    [WarningsAllowed(NullLabelWarning)]
    public void ACallerPassingNullIsWarnedAboutOnlyOnce()
    {
        for (var i = 0; i < 3; i++)
        {
            FirstCaller();
        }

        Expect.AreEqual(1, TimesWarnedAbout(nameof(FirstCaller)) - _firstCallerWarnings);
    }

    [Test]
    [WarningsAllowed(NullLabelWarning)]
    public void EachCallerPassingNullIsWarnedAbout()
    {
        for (var i = 0; i < 2; i++)
        {
            FirstCaller();
            SecondCaller();
        }

        Expect.AreEqual(1, TimesWarnedAbout(nameof(FirstCaller)) - _firstCallerWarnings);
        Expect.AreEqual(1, TimesWarnedAbout(nameof(SecondCaller)) - _secondCallerWarnings);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void FirstCaller()
    {
        DeepProfiler.Start(null);
        DeepProfiler.End();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void SecondCaller()
    {
        DeepProfiler.Start(null);
        DeepProfiler.End();
    }

    private static void ForgetCallers() =>
        DeepProfiler_Start_Patches.NullLabelCallersWarnedAbout.Clear();

    // The log combines identical messages in a row into one that counts its repeats.
    private static int TimesWarnedAbout(string caller) =>
        Log
            .Messages.Where(message =>
                message.type == LogMessageType.Warning
                && message.text.StartsWith(
                    $"[Loading Progress] {typeof(DeepProfilerNullLabelTests).FullName}.{caller} from {LoadingProgressMod.instance.Content.Name} {NullLabelWarning}",
                    StringComparison.Ordinal
                )
            )
            .Sum(message => message.repeats);
}
