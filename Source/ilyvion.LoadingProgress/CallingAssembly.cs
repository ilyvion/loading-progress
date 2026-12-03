namespace ilyvion.LoadingProgress;

/// <summary>
/// Runs other mods' code and knows whose it is while it runs, so a method that looks up its
/// caller's assembly and finds Loading Progress can be given the mod's.
/// </summary>
/// <remarks>
/// A call that is the last thing a method does can be compiled as a tail call, which takes the
/// method's own frame off the stack. The caller found is then whatever ran the method. For a mod's
/// <c>harmony.PatchAll()</c> that would apply all of Loading Progress's patches again, under the
/// mod's Harmony ID.
/// </remarks>
internal static class CallingAssembly
{
    private static readonly Assembly OwnAssembly = typeof(CallingAssembly).Assembly;

    // What the lookup finds when the game runs the code itself. It has no patches to apply.
    private static readonly Assembly GameAssembly = typeof(Mod).Assembly;

    [ThreadStatic]
    private static Assembly? _running;

    /// <summary>
    /// Runs the static constructor of <paramref name="type"/> for that type's assembly.
    /// </summary>
    internal static void RunStaticConstructor(Type type)
    {
        var previous = _running;
        _running = type.Assembly;
        try
        {
            RuntimeHelpers.RunClassConstructor(type.TypeHandle);
        }
        finally
        {
            _running = previous;
        }
    }

    /// <summary>
    /// Runs <paramref name="action"/> for the assembly its method is in.
    /// </summary>
    internal static void Run(Action action)
    {
        var previous = _running;
        _running = action.Method.Module.Assembly;
        try
        {
            action();
        }
        finally
        {
            _running = previous;
        }
    }

    /// <summary>
    /// The assembly a lookup that found <paramref name="found"/> should use: the one whose code is
    /// being run when it found Loading Progress, or the game's when none is; otherwise the one it
    /// found.
    /// </summary>
    internal static Assembly Correct(Assembly found) =>
        found == OwnAssembly ? _running ?? GameAssembly : found;
}

#if v1_7
// Harmony's overloads without an assembly parameter get it from Assembly.GetCallingAssembly().
// Loading Progress itself only calls the overloads that take the assembly.
[HarmonyPatch]
internal static class Harmony_CallingAssembly_Patches
{
    private static readonly MethodInfo _method_GetCallingAssembly = AccessTools.Method(
        typeof(Assembly),
        nameof(Assembly.GetCallingAssembly)
    );

    private static IEnumerable<MethodBase> TargetMethods() =>
        [
            AccessTools.DeclaredMethod(typeof(Harmony), nameof(Harmony.PatchAll), []),
            AccessTools.DeclaredMethod(typeof(Harmony), nameof(Harmony.PatchAllUncategorized), []),
            AccessTools.DeclaredMethod(
                typeof(Harmony),
                nameof(Harmony.PatchCategory),
                [typeof(string)]
            ),
            AccessTools.DeclaredMethod(
                typeof(Harmony),
                nameof(Harmony.UnpatchCategory),
                [typeof(string)]
            ),
        ];

    private static IEnumerable<CodeInstruction> Transpiler(
        IEnumerable<CodeInstruction> instructions,
        MethodBase original
    )
    {
        var found = false;
        foreach (var instruction in instructions)
        {
            yield return instruction;
            if (instruction.Calls(_method_GetCallingAssembly))
            {
                found = true;
                yield return CodeInstruction.Call(
                    typeof(CallingAssembly),
                    nameof(CallingAssembly.Correct)
                );
            }
        }

        if (!found)
        {
            LoadingProgressMod.Warning(
                $"Harmony.{original.Name}: Could not find a call to Assembly.GetCallingAssembly; "
                    + "mods that call it without an assembly may not be patched correctly."
            );
        }
    }
}
#endif
