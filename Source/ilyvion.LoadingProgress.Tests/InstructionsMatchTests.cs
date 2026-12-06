using System.Reflection.Emit;
using DevTools.Testing;

namespace ilyvion.LoadingProgress.Tests;

[TestFixture(TestType.MainMenu)]
internal sealed class InstructionsMatchTests
{
    private const string TestHarmonyId = "ilyvion.LoadingProgress.Tests.InstructionsMatch";

    private static readonly MethodInfo TargetMethod = AccessTools.DeclaredMethod(
        typeof(InstructionsMatchTests),
        nameof(Target)
    );

    private static readonly CodeMatch[] CallsTarget = [new(OpCodes.Call, TargetMethod)];

    private static int _transpilerRuns;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int Target() => 1;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int CallsTargetMethod() => Target() + 1;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int DoesNotCallTarget() => 2;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int HasTargetCallRemoved() => Target() + 3;

    private static IEnumerable<CodeInstruction> CountingTranspiler(
        IEnumerable<CodeInstruction> instructions
    )
    {
        _transpilerRuns++;
        return instructions;
    }

    private static IEnumerable<CodeInstruction> RemoveTargetCallTranspiler(
        IEnumerable<CodeInstruction> instructions
    )
    {
        foreach (var instruction in instructions)
        {
            yield return instruction.Calls(TargetMethod)
                ? new CodeInstruction(OpCodes.Ldc_I4_1).MoveLabelsFrom(instruction)
                : instruction;
        }
    }

    private static MethodInfo Method(string name) =>
        AccessTools.DeclaredMethod(typeof(InstructionsMatchTests), name);

    private static void Patch(string name, string transpiler) =>
        _ = new Harmony(TestHarmonyId).Patch(
            Method(name),
            transpiler: new HarmonyMethod(typeof(InstructionsMatchTests), transpiler)
        );

    [SetUp]
    public static void SetUp() => _transpilerRuns = 0;

    [TearDown]
    public static void TearDown() => new Harmony(TestHarmonyId).UnpatchAll(TestHarmonyId);

    [Test]
    public static void MatchesAMethodThatCallsTheTarget()
    {
        Patch(nameof(CallsTargetMethod), nameof(CountingTranspiler));

        Expect.IsTrue(Utilities.InstructionsMatch(Method(nameof(CallsTargetMethod)), CallsTarget));
    }

    // Running another mod's transpiler again can make it log its warnings a second time.
    [Test]
    public static void DoesNotRunTranspilersOnAMethodThatDoesNotCallTheTarget()
    {
        Patch(nameof(DoesNotCallTarget), nameof(CountingTranspiler));
        var runsAfterPatching = _transpilerRuns;

        Expect.IsFalse(Utilities.InstructionsMatch(Method(nameof(DoesNotCallTarget)), CallsTarget));
        Expect.AreEqual(runsAfterPatching, _transpilerRuns);
    }

    [Test]
    public static void DoesNotMatchAMethodWhoseCallAnotherModTranspiledAway()
    {
        Patch(nameof(HasTargetCallRemoved), nameof(RemoveTargetCallTranspiler));

        Expect.IsFalse(
            Utilities.InstructionsMatch(Method(nameof(HasTargetCallRemoved)), CallsTarget)
        );
    }

    // A finder reading the transpiled instructions itself would run every transpiler on every
    // method it looks at.
    [Test]
    public static void OnlyTheHelperReadsTranspiledInstructions()
    {
        var getCurrentInstructions = AccessTools
            .GetDeclaredMethods(typeof(PatchProcessor))
            .Where(method => method.Name == nameof(PatchProcessor.GetCurrentInstructions))
            .ToHashSet<MethodBase>();
        var helper = AccessTools.DeclaredMethod(
            typeof(Utilities),
            nameof(Utilities.InstructionsMatch)
        );

        List<string> offenders =
        [
            .. AccessTools
                .GetTypesFromAssembly(typeof(LoadingProgressMod).Assembly)
                .SelectMany(MethodsOf)
                .Where(method => method != helper && Calls(method, getCurrentInstructions))
                .Select(method => $"{method.DeclaringType}.{method.Name}"),
        ];

        Expect.AreEqual("", string.Join(", ", offenders));
        // Without this, a scan that stopped recognizing the call would find nothing and pass.
        Expect.IsTrue(Calls(helper, getCurrentInstructions));
    }

    private static IEnumerable<MethodBase> MethodsOf(Type type) =>
        AccessTools
            .GetDeclaredMethods(type)
            .Cast<MethodBase>()
            .Concat(AccessTools.GetDeclaredConstructors(type))
            .Where(method => method.GetMethodBody() != null);

    // The generator Harmony makes when given none copies the method's signature, which fails for a
    // generic method.
    private static bool Calls(MethodBase method, HashSet<MethodBase> called) =>
        PatchProcessor
            .ReadMethodBody(method, new DynamicMethod("Scan", typeof(void), []).GetILGenerator())
            .Any(instruction => instruction.Value is MethodBase target && called.Contains(target));
}
