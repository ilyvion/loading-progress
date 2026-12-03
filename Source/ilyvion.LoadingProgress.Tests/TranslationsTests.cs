using DevTools.Testing;

namespace ilyvion.LoadingProgress.Tests;

[TestFixture(TestType.MainMenu)]
internal sealed class TranslationsTests
{
    private const string Key = "LoadingProgress.FinishingUp";
    private const string TranslatedText = "Translated by the test";
    private const string MissingKeyWarning = "No translation found for";
    private const string LoadFailureWarning = "Failed to load translations from";

    private DirectoryInfo? _rootDir;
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
        _rootDir = LoadingProgressMod.instance.Content.rootDirInt;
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
        LoadingProgressMod.instance.Content.rootDirInt = _rootDir;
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

    // The loading screen looks its texts up on every GUI event, so a warning for each lookup
    // floods the log.
    [Test]
    [WarningsAllowed(MissingKeyWarning)]
    public static void AMissingKeyIsWarnedAboutOnlyOnce()
    {
        var key = UniqueMissingKey();

        for (var i = 0; i < 3; i++)
        {
            Expect.AreEqual(Translator.PseudoTranslated(key), Translations.GetTranslation(key));
        }

        Expect.AreEqual(1, TimesWarnedAbout(key));
    }

    [Test]
    [WarningsAllowed(MissingKeyWarning)]
    public static void EachMissingKeyIsWarnedAbout()
    {
        var firstKey = UniqueMissingKey();
        var secondKey = UniqueMissingKey();

        for (var i = 0; i < 2; i++)
        {
            _ = Translations.GetTranslation(firstKey);
            _ = Translations.GetTranslation(secondKey);
        }

        Expect.AreEqual(1, TimesWarnedAbout(firstKey));
        Expect.AreEqual(1, TimesWarnedAbout(secondKey));
    }

    [Test]
    [WarningsAllowed(MissingKeyWarning)]
    public static void AMissingKeyIsWarnedAboutAgainAfterTheTranslationsAreCleared()
    {
        var key = UniqueMissingKey();

        _ = Translations.GetTranslation(key);
        Translations.Clear();
        _ = Translations.GetTranslation(key);

        Expect.AreEqual(2, TimesWarnedAbout(key));
    }

    // An exception here escapes into the loading screen's draw code on every GUI event.
    [Test]
    [WarningsAllowed(MissingKeyWarning)]
    public void AMissingEnglishFolderFallsBackToTheKey()
    {
        _ = UseEmptyModFolder();

        ExpectFallbackToTheKey();
    }

    [Test]
    [WarningsAllowed(MissingKeyWarning, LoadFailureWarning)]
    public void EnglishFilesThatAllFailToParseFallBackToTheKey()
    {
        var keyedFolder = CreateEnglishKeyedFolder(UseEmptyModFolder());
        File.WriteAllText(Path.Combine(keyedFolder, "Keyed.xml"), $"<LanguageData><{Key}>");

        ExpectFallbackToTheKey();
        Expect.AreEqual(1, TimesWarnedAboutFailingToLoad(keyedFolder));
    }

#if v1_7
    // File.SetUnixFileMode doesn't exist in the .NET Framework that earlier versions build against.
    [Test]
    [WarningsAllowed(MissingKeyWarning, LoadFailureWarning)]
    public void AnUnreadableEnglishFolderFallsBackToTheKey()
    {
        if (OperatingSystem.IsWindows())
        {
            Test.Skip("Needs Unix file permissions");
            return;
        }

        var keyedFolder = CreateEnglishKeyedFolder(UseEmptyModFolder());
        var mode = File.GetUnixFileMode(keyedFolder);
        File.SetUnixFileMode(keyedFolder, UnixFileMode.None);
        try
        {
            ExpectFallbackToTheKey();
            Expect.AreEqual(1, TimesWarnedAboutFailingToLoad(keyedFolder));
        }
        finally
        {
            File.SetUnixFileMode(keyedFolder, mode);
        }
    }
#endif

    [Test]
    public void TheActiveLanguageIsUsedWhenTheEnglishFolderIsMissing()
    {
        _ = UseEmptyModFolder();

        Expect.AreEqual(TranslatedText, Translations.GetTranslation(Key));
    }

    // The English translations are read from the mod's root folder; the active language's come from
    // its load folders, which stay as they are.
    private string UseEmptyModFolder()
    {
        var modFolder = Path.Combine(_loadFolder, "EmptyMod");
        LoadingProgressMod.instance.Content.rootDirInt = Directory.CreateDirectory(modFolder);
        return modFolder;
    }

    private static string CreateEnglishKeyedFolder(string modFolder) =>
        Directory
            .CreateDirectory(
                Path.Combine(
                    modFolder,
                    "Common",
                    "Languages",
                    LanguageDatabase.DefaultLangFolderName,
                    "Keyed"
                )
            )
            .FullName;

    private static void ExpectFallbackToTheKey()
    {
        var key = UniqueMissingKey();

        for (var i = 0; i < 3; i++)
        {
            Expect.AreEqual(Translator.PseudoTranslated(key), Translations.GetTranslation(key));
        }

        Expect.AreEqual(1, TimesWarnedAbout(key));
    }

    private static int TimesWarnedAboutFailingToLoad(string path) =>
        Log
            .Messages.Where(message =>
                message.type == LogMessageType.Warning
                && message.text.StartsWith(
                    $"[Loading Progress] {LoadFailureWarning} {path}",
                    StringComparison.Ordinal
                )
            )
            .Sum(message => message.repeats);

    private static string UniqueMissingKey() => $"LoadingProgress.Missing{Guid.NewGuid():N}";

    // The log combines identical messages in a row into one that counts its repeats.
    private static int TimesWarnedAbout(string key) =>
        Log
            .Messages.Where(message =>
                message.type == LogMessageType.Warning
                && message.text == $"[Loading Progress] {MissingKeyWarning} {key}"
            )
            .Sum(message => message.repeats);

    // The language's name is unique to each test, so these are the test's own messages.
    private List<string> LoggedMessages() =>
        [
            .. Log
                .Messages.Select(message => message.text)
                .Where(text => text.Contains(_language, StringComparison.Ordinal)),
        ];
}
