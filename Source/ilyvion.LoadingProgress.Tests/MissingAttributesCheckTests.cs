using DevTools.Testing;

namespace ilyvion.LoadingProgress.Tests;

[TestFixture(TestType.MainMenu)]
internal sealed class MissingAttributesCheckTests
{
    private const string Failed =
        "[Loading Progress] Development mode's check for types that probably need a StaticConstructorOnStartup attribute failed.";
    private const string AllowedError =
        @"^\[Loading Progress\] Development mode's check for types that probably need a StaticConstructorOnStartup attribute failed\.";

    // Regression test: a throw from this check skipped FloatMenuMakerMap.Init(), which broke
    // right-click for the rest of the session.
    [Test]
    [ErrorsAllowed(AllowedError)]
    public static void AFailingCheckIsLoggedInsteadOfThrown()
    {
        // The shape the check fails with: its Parallel.ForEach wraps the field's TypeLoadException.
        var cause = new TypeLoadException(
            $"A type that can't be loaded, for the test. {Guid.NewGuid()}"
        );
        var exception = new AggregateException(cause);

        Expect.DoesNotThrow(() =>
            StaticConstructorOnStartupUtilityReplacement.RunMissingAttributesCheck(() =>
                throw exception
            )
        );

        var logged = LoggedErrorFor(cause);
        Expect.IsTrue(logged.StartsWith(Failed, StringComparison.Ordinal));
        Expect.IsTrue(logged.Contains(nameof(TypeLoadException), StringComparison.Ordinal));
    }

    [Test]
    public static void ACheckThatPassesRuns()
    {
        var ran = false;

        StaticConstructorOnStartupUtilityReplacement.RunMissingAttributesCheck(() => ran = true);

        Expect.IsTrue(ran);
    }

    private static string LoggedErrorFor(Exception exception) =>
        Log.Messages.LastOrDefault(message =>
            message.type == LogMessageType.Error
            && message.text.Contains(exception.Message, StringComparison.Ordinal)
        )?.text
        ?? "";
}
