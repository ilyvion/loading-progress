using DevTools.Testing;

namespace ilyvion.LoadingProgress.Tests;

[TestFixture(TestType.MainMenu)]
internal sealed class UnrecognizedEventKeyTests
{
    private bool _devMode;
    private bool _logVerbose;

    // The fields are set directly because the properties' setters apply all of the player's
    // preferences.
    [SetUp]
    public void SetUp()
    {
        _devMode = Prefs.data.devMode;
        _logVerbose = Prefs.data.logVerbose;
        Prefs.data.devMode = true;
    }

    [TearDown]
    public void TearDown()
    {
        Prefs.data.devMode = _devMode;
        Prefs.data.logVerbose = _logVerbose;
    }

    [Test]
    public static void AnUnrecognizedKeyIsNotLoggedInDevModeWhenVerboseLoggingIsOff()
    {
        Prefs.data.logVerbose = false;
        var key = UniqueKey();

        InGameLoadingSession.LogUnrecognizedKeyIfNeeded(key);

        Expect.IsEmpty(LoggedMessages(key));
    }

    [Test]
    public static void AnUnrecognizedKeyIsLoggedOnceWhenVerboseLoggingIsOn()
    {
        Prefs.data.logVerbose = true;
        var key = UniqueKey();

        InGameLoadingSession.LogUnrecognizedKeyIfNeeded(key);
        InGameLoadingSession.LogUnrecognizedKeyIfNeeded(key);

        ExpectLoggedOnce(key);
    }

    [Test]
    public static void AKeySeenWhileVerboseLoggingWasOffIsLoggedOnceItIsTurnedOn()
    {
        var key = UniqueKey();

        Prefs.data.logVerbose = false;
        InGameLoadingSession.LogUnrecognizedKeyIfNeeded(key);
        Prefs.data.logVerbose = true;
        InGameLoadingSession.LogUnrecognizedKeyIfNeeded(key);

        ExpectLoggedOnce(key);
    }

    [Test]
    public static void ARecognizedKeyIsNotLoggedWhenVerboseLoggingIsOn()
    {
        Prefs.data.logVerbose = true;

        InGameLoadingSession.LogUnrecognizedKeyIfNeeded("GeneratingMap");

        Expect.IsEmpty(LoggedMessages("GeneratingMap"));
    }

    private static string UniqueKey() => $"UnrecognizedKeyTest{Guid.NewGuid():N}";

    // Log merges a message with an identical one right before it, counting it in repeats.
    private static void ExpectLoggedOnce(string key)
    {
        var messages = LoggedMessages(key);
        Expect.AreEqual(1, messages.Count);
        Expect.All(
            messages,
            message =>
                message.repeats == 1
                && message.text.StartsWith(
                    "[Loading Progress][VERBOSE] In-game long event with key ",
                    StringComparison.Ordinal
                )
        );
    }

    private static List<LogMessage> LoggedMessages(string key) =>
        [
            .. Log.Messages.Where(message =>
                message.text.Contains($"event with key '{key}'", StringComparison.Ordinal)
            ),
        ];
}
