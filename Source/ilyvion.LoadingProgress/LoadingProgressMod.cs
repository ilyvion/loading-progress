using System.Diagnostics;
// The StartupImpact field below hides the namespace of the same name inside this class.
using ProfilerUtil = ilyvion.LoadingProgress.StartupImpact.StartupImpactProfilerUtil;

namespace ilyvion.LoadingProgress;

internal sealed class LoadingProgressMod : Mod
{
#pragma warning disable CS8618 // Set by constructor
    internal static LoadingProgressMod instance;
    internal StartupImpact.StartupImpact StartupImpact;
    internal Harmony harmony;
#pragma warning restore CS8618

    public LoadingProgressMod(ModContentPack content)
        : base(content)
    {
        instance = this;
        StartupImpact = new StartupImpact.StartupImpact();

        // The patch that times every other mod's constructor is applied below, so this one is
        // the only constructor it can never see; it is credited by hand instead.
        const string ownConstructor = "LoadingProgress.StartupImpact.ModConstructor";
        ProfilerUtil.StartModProfiler(content, ownConstructor);
        try
        {
            harmony = new(content.PackageId);
            harmony.PatchAllUncategorized(Assembly.GetExecutingAssembly());

            if (Settings.TrackStartupLoadingImpact)
            {
                harmony.PatchCategory(Assembly.GetExecutingAssembly(), "StartupImpact");
                if (Settings.TimeHarmonyHooks)
                {
                    LoadingProgress.StartupImpact.HookTiming.Activate(content);
                    StartupImpact.HarmonyHooksTimed = LoadingProgress
                        .StartupImpact
                        .HookTiming
                        .IsActive;
                }
            }
        }
        finally
        {
            ProfilerUtil.StopModProfiler(content, ownConstructor);
        }

        Message(
            $"Loading Progress v{content.ModMetaData.ModVersion} initialized! Enjoy the rest of your loading experience!"
        );
    }

    public static Settings Settings => instance.GetSettings<Settings>();

    public override void DoSettingsWindowContents(Rect inRect) =>
        Settings.DoSettingsWindowContents(inRect);

    public override string SettingsCategory() => Content.Name;

    public static void Message(string msg) => Log.Message("[Loading Progress] " + msg);

    public static void DevMessage(string msg)
    {
        if (Prefs.DevMode)
        {
            Log.Message($"[Loading Progress][DEV] " + msg);
        }
    }

    public static void VerboseMessage(string msg)
    {
        if (Prefs.LogVerbose)
        {
            Log.Message("[Loading Progress][VERBOSE] " + msg);
        }
    }

    /// <summary>
    /// Logs a message whose text is only built when verbose logging is on.
    /// </summary>
    public static void VerboseMessage(Func<string> produceMsg)
    {
        if (Prefs.LogVerbose)
        {
            VerboseMessage(produceMsg());
        }
    }

    [Conditional("DEBUG")]
    public static void Debug(string message)
    {
        ResumeLoggingIfStopped();
        DevMessage(message);
    }

    /// <summary>
    /// Turns logging back on if the game stopped it for reaching its message limit, so that debug
    /// messages are never lost.
    /// </summary>
    [Conditional("DEBUG")]
    internal static void ResumeLoggingIfStopped()
    {
        if (Log.reachedMaxMessagesLimit)
        {
            Log.ResetMessageCount();
        }
    }

    public static void Warning(string msg) => Log.Warning("[Loading Progress] " + msg);

    public static void Error(string msg) => Log.Error("[Loading Progress] " + msg);

    /// <summary>
    /// Logs a failure and the exception behind it, if any, as a single error.
    /// </summary>
    public static void Exception(string msg, Exception? e = null) =>
        Error(e == null ? msg : msg + "\n" + e);
}
