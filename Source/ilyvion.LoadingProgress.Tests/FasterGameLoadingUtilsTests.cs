using System.Reflection.Emit;
using DevTools.Testing;
using ilyvion.LoadingProgress.FasterGameLoading;

namespace ilyvion.LoadingProgress.Tests;

[TestFixture(TestType.MainMenu)]
internal sealed class FasterGameLoadingUtilsTests
{
    private const string FasterGameLoadingId = "taranchuk.fastergameloading";

    // The game appends "_steam" to a Workshop mod's package id while a local copy with the
    // same id is installed. The lookup used to compare that id, so a player with both copies
    // had Faster Game Loading go unseen: its early content loading was neither shown nor
    // taken into account.
    [Test]
    public static void TheWorkshopCopyIsFoundDespiteThePostfix()
    {
        var mod = ModWithId(FasterGameLoadingId, steamPostfix: true);

        Expect.IsTrue(
            mod.PackageId.EndsWith(ModMetaData.SteamModPostfix, StringComparison.Ordinal)
        );
        Expect.IsTrue(FasterGameLoadingUtils.IsFasterGameLoading(mod));
    }

    [Test]
    public static void ALocalCopyIsFound() =>
        Expect.IsTrue(
            FasterGameLoadingUtils.IsFasterGameLoading(
                ModWithId(FasterGameLoadingId, steamPostfix: false)
            )
        );

    [Test]
    public static void AnotherModIsNotTakenForIt() =>
        Expect.IsFalse(
            FasterGameLoadingUtils.IsFasterGameLoading(
                ModWithId("taranchuk.performanceoptimizer", steamPostfix: true)
            )
        );

    // A Faster Game Loading build for another RimWorld version has its assembly rejected by the
    // game, yet its types are still found by name; reading its settings then threw a
    // TypeLoadException every frame and left the loading screen black.
    [Test]
    public static void ARejectedAssemblyIsNotUsed() =>
        Expect.IsFalse(
            FasterGameLoadingUtils.IsUsableFasterGameLoading(LoadedModWithId(FasterGameLoadingId))
        );

    [Test]
    public static void AnAcceptedAssemblyIsUsed() =>
        Expect.IsTrue(
            FasterGameLoadingUtils.IsUsableFasterGameLoading(
                LoadedModWithId(FasterGameLoadingId, SettingsAssembly.Value)
            )
        );

    [Test]
    public static void AnotherLoadedModIsNotTakenForIt() =>
        Expect.IsFalse(
            FasterGameLoadingUtils.IsUsableFasterGameLoading(
                LoadedModWithId("taranchuk.performanceoptimizer", SettingsAssembly.Value)
            )
        );

    // An in-memory assembly holding a type with the name of Faster Game Loading's settings class.
    private static readonly Lazy<Assembly> SettingsAssembly = new(() =>
    {
        var assembly = AssemblyBuilder.DefineDynamicAssembly(
            new AssemblyName("LoadingProgress.Tests.FakeFasterGameLoading"),
            AssemblyBuilderAccess.Run
        );
        _ = assembly
            .DefineDynamicModule("LoadingProgress.Tests.FakeFasterGameLoading")
            .DefineType(
                FasterGameLoadingUtils.SettingsTypeName,
                TypeAttributes.Public | TypeAttributes.Abstract | TypeAttributes.Sealed
            )
            .CreateType();
        return assembly;
    });

    // A ModContentPack made without its constructor, which reads a mod folder from disk; the
    // fields set here are all the check reads.
    private static ModContentPack LoadedModWithId(
        string packageId,
        params Assembly[] loadedAssemblies
    )
    {
        var mod = AccessTools.CreateInstance<ModContentPack>();
        mod.packageIdPlayerFacingInt = packageId;
        mod.assemblies = new ModAssemblyHandler(mod);
        mod.assemblies.loadedAssemblies.AddRange(loadedAssemblies);
        return mod;
    }

    // A ModMetaData made without its constructor, which reads a mod folder from disk; the two
    // fields set here are all the package id getters read.
    private static ModMetaData ModWithId(string packageId, bool steamPostfix)
    {
        var mod = AccessTools.CreateInstance<ModMetaData>();
        mod.packageIdLowerCase = packageId;
        mod.appendPackageIdSteamPostfix = steamPostfix;
        return mod;
    }
}
