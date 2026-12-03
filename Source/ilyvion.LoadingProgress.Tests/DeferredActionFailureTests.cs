using DevTools.Testing;

namespace ilyvion.LoadingProgress.Tests;

[TestFixture(TestType.MainMenu)]
internal sealed class DeferredActionFailureTests
{
    private const string Prefix = "[Loading Progress] Could not execute post-long-event action";
    private const string AllowedError =
        @"^\[Loading Progress\] Could not execute post-long-event action";
    private const string NotOurs = "most likely not a problem with Loading Progress itself";

    private static ModContentPack Own => LoadingProgressMod.instance.Content;

    private static ModContentPack Core =>
        LoadedModManager.RunningModsListForReading.First(mod => mod.IsCoreMod);

    private static ModContentPack Other =>
        LoadedModManager.RunningModsListForReading.First(mod => mod != Own && !mod.IsCoreMod);

    [Test]
    public static void AFrameworksActionOnAnotherModsContentNamesBoth()
    {
        var message = DeferredActionFailure.Describe("Some.Code", Other, "unused", Core);

        Expect.IsTrue(
            message.StartsWith(
                $"Could not execute post-long-event action Some.Code from {Name(Other)}, working on content from {Name(Core)}.",
                StringComparison.Ordinal
            )
        );
        Expect.IsTrue(message.Contains(NotOurs, StringComparison.Ordinal));
    }

    [Test]
    public static void AModsActionOnItsOwnContentNamesItOnce()
    {
        var message = DeferredActionFailure.Describe("Some.Code", Other, "unused", Other);

        Expect.IsTrue(message.Contains($"from {Name(Other)}.", StringComparison.Ordinal));
        Expect.IsFalse(message.Contains("working on content", StringComparison.Ordinal));
    }

    [Test]
    public static void CodeNoModLoadedIsNamedByItsSource() =>
        Expect.IsTrue(
            DeferredActionFailure
                .Describe("Some.Code", null, "RimWorld", null)
                .Contains("Some.Code from RimWorld.", StringComparison.Ordinal)
        );

    [Test]
    public static void AFailureInvolvingThisModIsNotPassedOff()
    {
        Expect.IsFalse(
            DeferredActionFailure
                .Describe("Some.Code", Own, "unused", null)
                .Contains(NotOurs, StringComparison.Ordinal)
        );
        Expect.IsFalse(
            DeferredActionFailure
                .Describe("Some.Code", null, "RimWorld", Own)
                .Contains(NotOurs, StringComparison.Ordinal)
        );
    }

    // The engine's own code on a mod's def, as it queues for each def's graphics.
    [Test]
    [ErrorsAllowed(AllowedError)]
    public static void AnEngineActionOnAModsDefNamesTheGameAndTheMod()
    {
        var def = new ThingDef { modContentPack = Other };
        var exception = UniqueException();

        DeferredActionFailure.Report(def.PostLoad, exception);

        var text = LoggedErrorFor(exception);
        Expect.IsTrue(
            text.StartsWith(
                $"{Prefix} Verse.ThingDef.PostLoad from RimWorld, working on content from {Name(Other)}.",
                StringComparison.Ordinal
            )
        );
    }

    [Test]
    [ErrorsAllowed(AllowedError)]
    public static void AnActionThatCannotBeDescribedStillHasItsExceptionLogged()
    {
        var exception = UniqueException();

        DeferredActionFailure.Report(
            static () => { },
            exception,
            _ => throw new InvalidOperationException("A description that fails, for the test.")
        );

        Expect.IsTrue(
            LoggedErrorFor(exception)
                .Contains("A description that fails, for the test.", StringComparison.Ordinal)
        );
    }

    // Both passes that run deferred actions themselves used to log a failure without saying
    // which mod's action it was.
    [Test]
    [ErrorsAllowed(AllowedError)]
    public static void AnActionThatFailsDuringLoadingNamesItsMod()
    {
        var exception = UniqueException();

        LongEventHandler_ExecuteToExecuteWhenFinished_Patches.RunDeferredAction(
            () => throw exception,
            "Label",
            timed: false
        );

        ExpectNamesThisTest(exception, nameof(AnActionThatFailsDuringLoadingNamesItsMod));
    }

    [Test]
    [ErrorsAllowed(AllowedError)]
    public static void AnActionThatFailsInGameNamesItsMod()
    {
        var exception = UniqueException();
        var queue = LongEventHandler.toExecuteWhenFinished;
        List<Action> queued = [.. queue];
        var wasExecuting = LongEventHandler.executingToExecuteWhenFinished;
        queue.Clear();
        queue.Add(() => throw exception);
        try
        {
            foreach (var _ in InGameDeferredActionReplacement.ExecuteToExecuteWhenFinished(null))
            {
                // Each step runs one action.
            }
        }
        finally
        {
            queue.Clear();
            queue.AddRange(queued);
            LongEventHandler.executingToExecuteWhenFinished = wasExecuting;
        }

        ExpectNamesThisTest(exception, nameof(AnActionThatFailsInGameNamesItsMod));
    }

    // This test assembly is loaded by Loading Progress itself.
    private static void ExpectNamesThisTest(Exception exception, string test) =>
        Expect.IsTrue(
            LoggedErrorFor(exception)
                .StartsWith(
                    $"{Prefix} {typeof(DeferredActionFailureTests).FullName}.{test} from {Name(Own)}.",
                    StringComparison.Ordinal
                )
        );

    private static InvalidOperationException UniqueException() =>
        new($"A deferred action that fails, for the test. {Guid.NewGuid()}");

    private static string LoggedErrorFor(Exception exception) =>
        Log.Messages.LastOrDefault(message =>
            message.type == LogMessageType.Error
            && message.text.Contains(exception.Message, StringComparison.Ordinal)
        )?.text
        ?? "";

    private static string Name(ModContentPack mod) => $"'{mod.Name}' ({mod.PackageIdPlayerFacing})";
}
