using DevTools.Testing;

namespace ilyvion.LoadingProgress.Tests;

[TestFixture(TestType.MainMenu)]
internal sealed class VerboseMessageTests
{
    private const string Prefix = "[Loading Progress][VERBOSE] ";

    private bool _logVerbose;

    // The field is set directly because the property's setter applies all of the player's
    // preferences.
    [SetUp]
    public void SetUp() => _logVerbose = Prefs.data.logVerbose;

    [TearDown]
    public void TearDown() => Prefs.data.logVerbose = _logVerbose;

    [Test]
    public static void AMessageIsLoggedWithItsPrefixWhenVerboseLoggingIsOn()
    {
        Prefs.data.logVerbose = true;
        var text = UniqueText();

        LoadingProgressMod.VerboseMessage(text);

        Expect.IsTrue(IsLogged(Prefix + text));
    }

    [Test]
    public static void AMessageIsNotLoggedWhenVerboseLoggingIsOff()
    {
        Prefs.data.logVerbose = false;
        var text = UniqueText();

        LoadingProgressMod.VerboseMessage(text);

        Expect.IsFalse(IsLogged(Prefix + text));
    }

    [Test]
    public static void AProducedMessageIsLoggedWithItsPrefixWhenVerboseLoggingIsOn()
    {
        Prefs.data.logVerbose = true;
        var text = UniqueText();

        LoadingProgressMod.VerboseMessage(() => text);

        Expect.IsTrue(IsLogged(Prefix + text));
    }

    [Test]
    public static void AProducedMessageIsNotBuiltWhenVerboseLoggingIsOff()
    {
        Prefs.data.logVerbose = false;
        var built = false;
        var text = UniqueText();

        LoadingProgressMod.VerboseMessage(() =>
        {
            built = true;
            return text;
        });

        Expect.IsFalse(built);
        Expect.IsFalse(IsLogged(Prefix + text));
    }

    private static string UniqueText() => $"Verbose message test {Guid.NewGuid()}";

    private static bool IsLogged(string text) => Log.Messages.Any(message => message.text == text);
}
