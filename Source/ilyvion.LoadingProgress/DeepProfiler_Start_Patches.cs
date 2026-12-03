using System.Collections.Concurrent;
using System.Diagnostics;
using ilyvion.LoadingProgress.StartupImpact;

namespace ilyvion.LoadingProgress;

// DeepProfiler.Start/End form a proper push/pop stack in the base game (see
// ThreadLocalDeepProfiler), but we only ever hooked Start. That meant the label of a short
// nested scope (e.g. "Reload strings") stuck around as "current activity" for however long
// the *parent* scope kept working afterward, since nothing ever restored it on End(). We
// mirror the base game's stack here so End() can put the parent's label back.
//
// This has to be thread-local, just like the base game's own ThreadLocalDeepProfiler:
// DeepProfiler.Start/End get called concurrently from worker threads during things like
// DirectXmlCrossRefLoader's GenThreading.ParallelForEach, and a single shared Stack<T> isn't
// thread-safe, so concurrent push/pop from multiple threads corrupted it (Peek() throwing
// "Stack empty" despite a Count check right before it).
internal static class DeepProfilerLabelStack
{
    [field: ThreadStatic]
    internal static Stack<string?> Labels => field ??= new Stack<string?>();
}

[HarmonyPatch(typeof(DeepProfiler), nameof(DeepProfiler.Start))]
internal static class DeepProfiler_Start_Patches
{
    // Used as a set. Start gets called from worker threads too.
    internal static readonly ConcurrentDictionary<string, byte> NullLabelCallersWarnedAbout = new();

    private static void Prefix(string label)
    {
        if (label == null)
        {
            // Frame 0 is this prefix, 1 is the patched DeepProfiler.Start and 2 is its caller.
            WarnAboutNullLabel(new StackFrame(2).GetMethod());
        }
        else
        {
            // Once startup is finished, CurrentLoadingActivity's StageRules never match anything
            // again (the list is pruned down to just the Finished-stage rule by then), so calling
            // its setter for every in-game label would still take the dev-mode unmatched-activity
            // lock for nothing on every DeepProfiler.Start() in the game, session or not.
            if (LoadingProgressWindow.CurrentStage != LoadingStage.Finished)
            {
                LoadingProgressWindow.CurrentLoadingActivity = label;
            }
            if (
                label == LoadingProgressWindow.LoadingFinishedLabel
                && LoadingProgressMod.instance.StartupImpact.WasTrackingEnabledAtStartup
            )
            {
                LoadingProgressMod.instance.StartupImpact.FinishLoading();
                // The label opens inside the interface's own long event, whose rest runs before
                // the post-load tracker next looks, so its timing starts here.
                PostLoadTracker.StartAtClockStop();
            }
            InGameLoadingSession.OnProfilerLabel(label);
        }
        DeepProfilerLabelStack.Labels.Push(label);
    }

    private static void WarnAboutNullLabel(MethodBase? caller)
    {
        var declaringType = caller?.DeclaringType;
        var callerDescription =
            declaringType != null && caller != null
                ? $"{declaringType.FullName}.{caller.Name}"
                : "[unknown caller]";
        if (!NullLabelCallersWarnedAbout.TryAdd(callerDescription, 0))
        {
            return;
        }

        var mod =
            declaringType != null ? Utilities.FindModByAssembly(declaringType.Assembly) : null;
        LoadingProgressMod.Warning(
            $"{callerDescription} from {mod?.Name ?? "[unknown mod]"} called DeepProfiler.Start without a label. "
                + "This is a mistake in the code making the call: it should always pass a label naming the step it's starting. "
                + "Without one, neither Loading Progress nor the game's own profiler output can show what the step is. "
                + "Please report this to the mod's author. Further calls from the same method won't be logged."
        );
    }
}

[HarmonyPatch(typeof(DeepProfiler), nameof(DeepProfiler.End))]
internal static class DeepProfiler_End_Patches
{
    private static void Prefix()
    {
        if (DeepProfilerLabelStack.Labels.Count == 0)
        {
            // Unbalanced End() call (started before we were around to see the matching
            // Start(), or vice versa); nothing sensible to restore.
            return;
        }
        _ = DeepProfilerLabelStack.Labels.Pop();
        if (DeepProfilerLabelStack.Labels.Count > 0)
        {
            var parentLabel = DeepProfilerLabelStack.Labels.Peek();
            if (parentLabel != null)
            {
                // Raw setter only: this is just restoring what's displayed, not a new
                // Start() event. Going through the CurrentLoadingActivity property setter
                // here would re-trigger stage/progress side effects (e.g. incrementing the
                // "X Worker"/"ParseValueAndReturnDef" progress counters a second time for
                // the same item) since some parent labels also match those patterns.
                LoadingProgressWindow.SetCurrentLoadingActivityRaw(parentLabel);
            }
            InGameLoadingSession.OnProfilerLabelRestored(parentLabel);
        }
    }
}
