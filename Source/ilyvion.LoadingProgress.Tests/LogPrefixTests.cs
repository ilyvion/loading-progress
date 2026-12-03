using System.Reflection.Emit;
using DevTools.Testing;

namespace ilyvion.LoadingProgress.Tests;

[TestFixture(TestType.MainMenu)]
internal sealed class LogPrefixTests
{
    // The types that may write to the game's log themselves.
    private static readonly HashSet<Type> MayLogDirectly =
    [
        // Adds the prefix for everything else.
        typeof(LoadingProgressMod),
        // Adds the prefix itself, since it logs each failure once.
        typeof(LongEventHandler_LongEventsUpdate_Patches),
        // Reports another mod's failing static constructor in the engine's own words.
        typeof(StaticConstructorOnStartupUtilityReplacement),
    ];

    // Several failures used to be logged without the mod's name, some in the engine's own words,
    // so nothing in the log's text said they came from this mod.
    [Test]
    public static void EverythingIsLoggedThroughTheHelpersThatAddThePrefix()
    {
        List<string> offenders =
        [
            .. AccessTools
                .GetTypesFromAssembly(typeof(LoadingProgressMod).Assembly)
                .Where(type => !MayLogDirectly.Contains(OutermostType(type)))
                .SelectMany(MethodsOf)
                .Where(LogsDirectly)
                .Select(method => $"{method.DeclaringType}.{method.Name}"),
        ];

        Expect.AreEqual("", string.Join(", ", offenders));
    }

    // Without this, a scan that stopped recognizing log calls would find nothing and pass.
    [Test]
    public static void TheScanRecognizesALogCall()
    {
        Expect.IsTrue(
            LogsDirectly(
                AccessTools.Method(typeof(LoadingProgressMod), nameof(LoadingProgressMod.Warning))
            )
        );
        // An iterator's body is on a nested type.
        Expect.IsTrue(
            AccessTools
                .GetTypesFromAssembly(typeof(LoadingProgressMod).Assembly)
                .Where(type =>
                    OutermostType(type) == typeof(StaticConstructorOnStartupUtilityReplacement)
                )
                .SelectMany(MethodsOf)
                .Any(LogsDirectly)
        );
    }

    private static Type OutermostType(Type type)
    {
        while (type.DeclaringType is { } outer)
        {
            type = outer;
        }
        return type;
    }

    private static IEnumerable<MethodBase> MethodsOf(Type type) =>
        AccessTools
            .GetDeclaredMethods(type)
            .Cast<MethodBase>()
            .Concat(AccessTools.GetDeclaredConstructors(type))
            .Where(method => method.GetMethodBody() != null);

    // The generator Harmony makes when given none copies the method's signature, which fails for a
    // generic method.
    private static bool LogsDirectly(MethodBase method) =>
        PatchProcessor
            .ReadMethodBody(method, new DynamicMethod("Scan", typeof(void), []).GetILGenerator())
            .Any(instruction =>
                instruction.Value is MethodInfo called
                && called.DeclaringType == typeof(Log)
                && called.Name
                    is nameof(Log.Message)
                        or nameof(Log.Warning)
                        or nameof(Log.WarningOnce)
                        or nameof(Log.Error)
                        or nameof(Log.ErrorOnce)
            );
}
