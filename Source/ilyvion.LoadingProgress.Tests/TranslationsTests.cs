using DevTools.Testing;

namespace ilyvion.LoadingProgress.Tests;

[TestFixture(TestType.MainMenu)]
internal sealed class TranslationsTests
{
    private const string Key = "LoadingProgress.FinishingUp";
    private const string TranslatedText = "Translated by the test";

    private bool _logVerbose;
    private string _langFolderName = "";
    private string _language = "";
    private string _loadFolder = "";

    // Gives the mod an extra load folder with a translation to a language no other mod has, and
    // makes that the active language. The fields are set directly because the properties' setters
    // apply all of the player's preferences.
    [SetUp]
    public void SetUp()
    {
        _logVerbose = Prefs.data.logVerbose;
        _langFolderName = Prefs.data.langFolderName;

        _language = $"TestLanguage{Guid.NewGuid():N}";
        _loadFolder = Path.Combine(Path.GetTempPath(), $"lp-translations-{Guid.NewGuid():N}");
        var keyedFolder = Path.Combine(_loadFolder, "Languages", _language, "Keyed");
        _ = Directory.CreateDirectory(keyedFolder);
        File.WriteAllText(
            Path.Combine(keyedFolder, "Keyed.xml"),
            $"<LanguageData><{Key}>{TranslatedText}</{Key}></LanguageData>"
        );

        LoadingProgressMod.instance.Content.foldersToLoadDescendingOrder.Add(_loadFolder);
        Prefs.data.langFolderName = _language;
        Translations.Clear();
    }

    [TearDown]
    public void TearDown()
    {
        Prefs.data.logVerbose = _logVerbose;
        Prefs.data.langFolderName = _langFolderName;
        _ = LoadingProgressMod.instance.Content.foldersToLoadDescendingOrder.Remove(_loadFolder);
        Translations.Clear();
        Directory.Delete(_loadFolder, recursive: true);
    }

    [Test]
    public void LoadingTheActiveLanguageIsNotLoggedWhenVerboseLoggingIsOff()
    {
        Prefs.data.logVerbose = false;

        Expect.AreEqual(TranslatedText, Translations.GetTranslation(Key));

        Expect.IsEmpty(LoggedMessages());
    }

    [Test]
    public void LoadingTheActiveLanguageIsLoggedWhenVerboseLoggingIsOn()
    {
        Prefs.data.logVerbose = true;

        Expect.AreEqual(TranslatedText, Translations.GetTranslation(Key));

        var messages = LoggedMessages();
        Expect.AreEqual(1, messages.Count);
        Expect.All(
            messages,
            message =>
                message.StartsWith(
                    $"[Loading Progress][VERBOSE] Loaded translations for {_language} from {LoadingProgressMod.instance.Content.Name} from ",
                    StringComparison.Ordinal
                )
        );
    }

    // The language's name is unique to each test, so these are the test's own messages.
    private List<string> LoggedMessages() =>
        [
            .. Log
                .Messages.Select(message => message.text)
                .Where(text => text.Contains(_language, StringComparison.Ordinal)),
        ];
}
