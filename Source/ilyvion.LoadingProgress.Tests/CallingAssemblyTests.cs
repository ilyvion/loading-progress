#if v1_7
using System.Reflection.Emit;
using DevTools.Testing;

namespace ilyvion.LoadingProgress.Tests;

/// <summary>
/// Which assembly Harmony's methods that work out their caller's assembly use when a mod's code,
/// run by Loading Progress, calls them as its last act. That call can be compiled as a tail call,
/// which takes the mod's own frame off the stack, so Loading Progress is the caller Harmony finds.
/// </summary>
/// <remarks>
/// The code is emitted with the <c>tail.</c> prefix, so the frame is gone whatever the compiler
/// would have chosen.
/// </remarks>
[TestFixture(TestType.MainMenu)]
internal sealed class CallingAssemblyTests
{
    private const string TestHarmonyId = "ilyvion.LoadingProgress.Tests.CallingAssembly";
    private const string Category = "ilyvion.LoadingProgress.Tests.NoSuchCategory";

    private static readonly List<Assembly> Received = [];

    // Read by the emitted code.
    public static readonly Harmony Caller = new(TestHarmonyId + ".Caller");

    private static readonly string[] MethodNames =
    [
        nameof(Harmony.PatchAll),
        nameof(Harmony.PatchAllUncategorized),
        nameof(Harmony.PatchCategory),
        nameof(Harmony.UnpatchCategory),
    ];

    // Stands in for the overloads that take the assembly, so nothing is patched.
    private static bool RecordPrefix(Assembly assembly)
    {
        Received.Add(assembly);
        return false;
    }

    private static Type[] ArgumentsOf(string name) =>
        name is nameof(Harmony.PatchCategory) or nameof(Harmony.UnpatchCategory)
            ? [typeof(string)]
            : [];

    [SetUp]
    public static void SetUp()
    {
        Received.Clear();
        foreach (var name in MethodNames)
        {
            _ = new Harmony(TestHarmonyId).Patch(
                AccessTools.DeclaredMethod(
                    typeof(Harmony),
                    name,
                    [typeof(Assembly), .. ArgumentsOf(name)]
                ),
                prefix: new HarmonyMethod(typeof(CallingAssemblyTests), nameof(RecordPrefix))
            );
        }
    }

    [TearDown]
    public static void TearDown() => new Harmony(TestHarmonyId).UnpatchAll(TestHarmonyId);

    private static void EmitTailCall(ILGenerator il, string name)
    {
        var arguments = ArgumentsOf(name);
        il.Emit(
            OpCodes.Ldsfld,
            AccessTools.DeclaredField(typeof(CallingAssemblyTests), nameof(Caller))
        );
        if (arguments.Length > 0)
        {
            il.Emit(OpCodes.Ldstr, Category);
        }
        il.Emit(OpCodes.Tailcall);
        il.Emit(OpCodes.Callvirt, AccessTools.DeclaredMethod(typeof(Harmony), name, arguments));
        il.Emit(OpCodes.Ret);
    }

    // An action belonging to this assembly whose last act is a tail call to the named method.
    private static Action TailCallingAction(string name)
    {
        var method = new DynamicMethod(name, typeof(void), [], typeof(CallingAssemblyTests), true);
        EmitTailCall(method.GetILGenerator(), name);
        return (Action)method.CreateDelegate(typeof(Action));
    }

    // A type in an assembly of its own whose static constructor does the same.
    private static Type TypeWithTailCallingStaticConstructor(string name)
    {
        var type = AssemblyBuilder
            .DefineDynamicAssembly(
                new AssemblyName($"{TestHarmonyId}.{name}"),
                AssemblyBuilderAccess.Run
            )
            .DefineDynamicModule("Main")
            .DefineType("Startup", TypeAttributes.Public);
        EmitTailCall(type.DefineTypeInitializer().GetILGenerator(), name);
        return type.CreateType();
    }

    private static void ExpectReceived(Assembly expected)
    {
        Expect.AreEqual(1, Received.Count);
        Expect.AreEqual(expected, Received[0]);
    }

    [Test]
    public static void AStaticConstructorsTailCallIsForItsOwnAssembly(
        [Parameters(
            nameof(Harmony.PatchAll),
            nameof(Harmony.PatchAllUncategorized),
            nameof(Harmony.PatchCategory),
            nameof(Harmony.UnpatchCategory)
        )]
            string name
    )
    {
        var type = TypeWithTailCallingStaticConstructor(name);

        CallingAssembly.RunStaticConstructor(type);

        ExpectReceived(type.Assembly);
    }

    [Test]
    public static void ADeferredActionsTailCallIsForItsOwnAssembly(
        [Parameters(
            nameof(Harmony.PatchAll),
            nameof(Harmony.PatchAllUncategorized),
            nameof(Harmony.PatchCategory),
            nameof(Harmony.UnpatchCategory)
        )]
            string name
    )
    {
        LongEventHandler_ExecuteToExecuteWhenFinished_Patches.RunDeferredAction(
            TailCallingAction(name),
            name,
            timed: false
        );

        ExpectReceived(typeof(CallingAssemblyTests).Assembly);
    }

    [Test]
    public static void LoadingProgressIsNeverTheCallerWhenNoModsCodeIsRun() =>
        Expect.AreEqual(
            typeof(Mod).Assembly,
            CallingAssembly.Correct(typeof(CallingAssembly).Assembly)
        );

    [Test]
    public static void AnotherCallerIsLeftAlone()
    {
        Assembly? corrected = null;

        CallingAssembly.Run(() => corrected = CallingAssembly.Correct(typeof(Harmony).Assembly));

        Expect.AreEqual(typeof(Harmony).Assembly, corrected);
    }

    [Test]
    public static void CodeThatThrowsIsNoLongerTheCallerAfterwards()
    {
        try
        {
            CallingAssembly.Run(() => throw new InvalidOperationException("For the test."));
        }
        catch (InvalidOperationException) { }

        Expect.AreEqual(
            typeof(Mod).Assembly,
            CallingAssembly.Correct(typeof(CallingAssembly).Assembly)
        );
    }
}
#endif
