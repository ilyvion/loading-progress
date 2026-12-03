using ilyvion.LoadingProgress.StartupImpact;

namespace ilyvion.LoadingProgress;

/// <summary>
/// Reports a deferred action that threw, naming the mods it involves.
/// </summary>
internal static class DeferredActionFailure
{
    // The engine's own words for this failure, so a search for them finds this message too.
    private const string Failure = "Could not execute post-long-event action";

    internal static void Report(Action action, Exception exception) =>
        Report(action, exception, Describe);

    /// <summary>
    /// <see cref="Report(Action, Exception)"/>, describing the action with
    /// <paramref name="describe"/>. The exception is logged even when describing the action
    /// fails.
    /// </summary>
    internal static void Report(Action action, Exception exception, Func<Action, string> describe)
    {
        string message;
        try
        {
            message = describe(action);
        }
        catch (Exception e)
        {
            message = $"{Failure}. (Could not find out which mod it's from: {e.Message})";
        }
        LoadingProgressMod.Exception(message, exception);
    }

    private static string Describe(Action action)
    {
        var assembly = action.Method.DeclaringType?.Assembly;
        var codeOwner = StartupImpactProfilerUtil.OwnerOfCode(assembly, out var isBaseGame);
        return Describe(
            PostLoadTracker.DescribeCode(action.Method.DeclaringType, action.Method.Name),
            codeOwner,
            isBaseGame ? "RimWorld" : assembly?.GetName().Name ?? "an unknown source",
            DeferredActionOwner.OwningContentPack(action)
        );
    }

    /// <summary>
    /// The message for a failed action that runs <paramref name="code"/>, which belongs to
    /// <paramref name="codeOwner"/>, or to <paramref name="codeSource"/> when no mod loaded it,
    /// and works on content from <paramref name="contentOwner"/>, when it can be traced to any.
    /// </summary>
    internal static string Describe(
        string code,
        ModContentPack? codeOwner,
        string codeSource,
        ModContentPack? contentOwner
    )
    {
        var message = $"{Failure} {code} from {(codeOwner == null ? codeSource : Name(codeOwner))}";
        if (contentOwner != null && contentOwner != codeOwner)
        {
            message += $", working on content from {Name(contentOwner)}";
        }
        message += ".";

        var own = LoadingProgressMod.instance.Content;
        return codeOwner == own || contentOwner == own
            ? message
            : message
                + " Loading Progress only runs this action on the game's behalf, so this is most likely not a problem with Loading Progress itself.";
    }

    private static string Name(ModContentPack mod) => $"'{mod.Name}' ({mod.PackageIdPlayerFacing})";
}
