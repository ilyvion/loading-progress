using System.Collections.Concurrent;
using DevTools.Testing;

namespace ilyvion.LoadingProgress.Tests;

[TestFixture(TestType.MainMenu)]
internal sealed class FindModByAssemblyTests
{
    private const int ThreadCount = 8;
    private const int Rounds = 200;

    [SetUp]
    public static void SetUp() => Utilities.ModAssemblyCache.Clear();

    [Test]
    public static void FindsTheModThatLoadedTheAssembly()
    {
        // The second lookup is answered from the cache.
        for (var i = 0; i < 2; i++)
        {
            Expect.ReferencesAreEqual(
                LoadingProgressMod.instance.Content,
                Utilities.FindModByAssembly(typeof(FindModByAssemblyTests).Assembly)
            );
        }
    }

    [Test]
    public static void FindsNoModForAnAssemblyNoModLoaded()
    {
        for (var i = 0; i < 2; i++)
        {
            Expect.IsNull(Utilities.FindModByAssembly(typeof(Thing).Assembly));
        }
    }

    // DeepProfiler.Start looks mods up on whichever thread called it, including worker threads.
    [Test]
    public static void LookupsOnSeveralThreadsAtOnceDoNotCorruptTheCache()
    {
        var assemblies = AppDomain.CurrentDomain.GetAssemblies();
        var expected = assemblies.ToDictionary(
            assembly => assembly,
            assembly =>
                LoadedModManager.RunningMods.FirstOrDefault(mod =>
                    mod.assemblies.loadedAssemblies.Contains(assembly)
                )
        );
        var exceptions = new ConcurrentQueue<Exception>();
        var wrongResults = 0;
        var lostEntries = 0;

        for (var round = 0; round < Rounds; round++)
        {
            Utilities.ModAssemblyCache.Clear();

            using var start = new Barrier(ThreadCount);
            var threads = new Thread[ThreadCount];
            for (var i = 0; i < ThreadCount; i++)
            {
                var offset = i * assemblies.Length / ThreadCount;
                threads[i] = new Thread(() =>
                {
                    try
                    {
                        start.SignalAndWait();
                        for (var j = 0; j < assemblies.Length; j++)
                        {
                            var assembly = assemblies[(offset + j) % assemblies.Length];
                            if (Utilities.FindModByAssembly(assembly) != expected[assembly])
                            {
                                _ = Interlocked.Increment(ref wrongResults);
                            }
                        }
                    }
                    catch (Exception e)
                    {
                        exceptions.Enqueue(e);
                    }
                })
                {
                    IsBackground = true,
                };
            }

            foreach (var thread in threads)
            {
                thread.Start();
            }
            foreach (var thread in threads)
            {
                thread.Join();
            }

            lostEntries += assemblies.Count(assembly =>
                !Utilities.ModAssemblyCache.ContainsKey(assembly)
            );
        }

        Expect.AreEqual(0, exceptions.Count, exceptions.FirstOrDefault()?.ToString());
        Expect.AreEqual(0, wrongResults);
        Expect.AreEqual(0, lostEntries);
    }
}
