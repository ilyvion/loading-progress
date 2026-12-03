using DevTools.Testing;

namespace ilyvion.LoadingProgress.Tests;

[TestFixture(TestType.MainMenu)]
internal sealed class DevMessageTests
{
    private bool _devMode;

    // The field is set directly because the property's setter applies all of the player's
    // preferences.
    [SetUp]
    public void SetUp() => _devMode = Prefs.data.devMode;

    [TearDown]
    public void TearDown() => Prefs.data.devMode = _devMode;

    [Test]
    public static void AMessageIsLoggedWithItsPrefixInDevMode()
    {
        Prefs.data.devMode = true;
        var text = UniqueText();

        LoadingProgressMod.DevMessage(text);

        Expect.IsTrue(
            Log.Messages.Any(message => message.text == "[Loading Progress][DEV] " + text)
        );
    }

    [Test]
    public static void AMessageIsNotLoggedOutsideDevMode()
    {
        Prefs.data.devMode = false;
        var text = UniqueText();

        LoadingProgressMod.DevMessage(text);

        Expect.IsFalse(
            Log.Messages.Any(message => message.text.Contains(text, StringComparison.Ordinal))
        );
    }

    private static string UniqueText() => $"Dev message test {Guid.NewGuid()}";
}
