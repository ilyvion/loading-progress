using DevTools.Testing;
using ilyvion.LoadingProgress.ColorPicker;

namespace ilyvion.LoadingProgress.Tests;

[TestFixture(TestType.MainMenu)]
internal sealed class DebugMessageTests
{
    private const int MessageCount = 100;

    private bool _devMode;
    private int _messageCount;

    // The field is set directly because the property's setter applies all of the player's
    // preferences.
    [SetUp]
    public void SetUp()
    {
        _devMode = Prefs.data.devMode;
        _messageCount = Log.messageCount;
        Prefs.data.devMode = true;
    }

    [TearDown]
    public void TearDown()
    {
        Prefs.data.devMode = _devMode;
        Log.reachedMaxMessagesLimit = false;
        Log.messageCount = _messageCount;
    }

    [Test]
    public static void AMessageIsLoggedAfterTheMessageLimitWasReached() =>
        ExpectLoggedAfterTheMessageLimitWasReached(text => LoadingProgressMod.Debug(text));

    [Test]
    public static void AColorPickerMessageIsLoggedAfterTheMessageLimitWasReached() =>
        ExpectLoggedAfterTheMessageLimitWasReached(text => Dialog_ColorPicker.Debug(text));

    // Every message used to reset the count, so the game's protection against log spam never
    // kicked in.
    [Test]
    public static void AMessageLeavesTheCountAloneBeforeTheMessageLimitIsReached() =>
        ExpectCountLeftAlone(text => LoadingProgressMod.Debug(text));

    [Test]
    public static void AColorPickerMessageLeavesTheCountAloneBeforeTheMessageLimitIsReached() =>
        ExpectCountLeftAlone(text => Dialog_ColorPicker.Debug(text));

    private static void ExpectLoggedAfterTheMessageLimitWasReached(Action<string> debug)
    {
        var text = UniqueText();
        Log.reachedMaxMessagesLimit = true;

        debug(text);

        Expect.IsFalse(Log.reachedMaxMessagesLimit);
        Expect.IsTrue(IsLogged(text));
    }

    private static void ExpectCountLeftAlone(Action<string> debug)
    {
        var text = UniqueText();
        Log.messageCount = MessageCount;

        debug(text);

        Expect.GreaterThanOrEqualTo(Log.messageCount, MessageCount);
        Expect.IsTrue(IsLogged(text));
    }

    private static string UniqueText() => $"Debug message test {Guid.NewGuid()}";

    private static bool IsLogged(string text) =>
        Log.Messages.Any(message => message.text.Contains(text, StringComparison.Ordinal));
}
