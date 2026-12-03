using DevTools.Testing;

namespace ilyvion.LoadingProgress.Tests;

[TestFixture(TestType.MainMenu)]
internal sealed class ExceptionMessageTests
{
    private const string SimulatedFailure = "Simulated failure for the test";

    [Test]
    [ErrorsAllowed(SimulatedFailure)]
    public static void AFailureAndItsExceptionAreLoggedAsOneErrorWithThePrefix()
    {
        var text = UniqueText();
        var exception = new InvalidOperationException($"Exception behind: {text}");

        LoadingProgressMod.Exception(text, exception);

        ExpectOnlyError(text, $"[Loading Progress] {text}\n{exception}");
    }

    [Test]
    [ErrorsAllowed(SimulatedFailure)]
    public static void AFailureWithoutAnExceptionIsLoggedAsAnErrorWithThePrefix()
    {
        var text = UniqueText();

        LoadingProgressMod.Exception(text);

        ExpectOnlyError(text, $"[Loading Progress] {text}");
    }

    private static string UniqueText() => $"{SimulatedFailure} {Guid.NewGuid()}";

    // The text is unique to each test, so every message containing it is the test's own.
    private static void ExpectOnlyError(string text, string expected)
    {
        List<LogMessage> messages =
        [
            .. Log.Messages.Where(message => message.text.Contains(text, StringComparison.Ordinal)),
        ];

        Expect.AreEqual(1, messages.Count);
        Expect.All(messages, message => message.type == LogMessageType.Error);
        Expect.All(messages, message => message.text == expected);
    }
}
