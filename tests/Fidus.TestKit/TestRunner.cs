using System.Diagnostics;
using System.Reflection;

namespace Fidus.TestKit;

/// <summary>Finds [Fact] methods by reflection, runs each on a fresh instance of its class (as xUnit
/// does), prints one line per test and returns a process exit code.</summary>
public static class TestRunner
{
    public static async Task<int> RunAsync(Assembly assembly, string[] args)
    {
        string? filter = args.Length > 0 ? args[0] : null;
        int passed = 0, failed = 0;
        var total = Stopwatch.StartNew();

        var tests = assembly.GetTypes()
            .Where(t => t.IsClass && t.IsPublic && !t.IsAbstract)
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            .Where(m => m.GetCustomAttribute<FactAttribute>() is not null)
            .OrderBy(m => m.DeclaringType!.Name).ThenBy(m => m.MetadataToken)
            .ToList();

        foreach (MethodInfo test in tests)
        {
            string name = $"{test.DeclaringType!.Name}.{test.Name}";
            if (filter is not null && !name.Contains(filter, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var timer = Stopwatch.StartNew();
            try
            {
                object instance = Activator.CreateInstance(test.DeclaringType)!;
                try
                {
                    object? result = test.Invoke(instance, null);
                    if (result is Task task)
                    {
                        await task;
                    }
                }
                finally
                {
                    if (instance is IDisposable d) { d.Dispose(); }
                }
                passed++;
                Console.WriteLine($"PASS {name} ({timer.ElapsedMilliseconds} ms)");
            }
            catch (Exception e)
            {
                failed++;
                Exception inner = e is TargetInvocationException { InnerException: { } i } ? i : e;
                Console.WriteLine($"FAIL {name}");
                Console.WriteLine($"  {inner.GetType().Name}: {inner.Message.ReplaceLineEndings("\n  ")}");
                if (inner is not AssertException)
                {
                    Console.WriteLine(inner.StackTrace);
                }
            }
        }

        Console.WriteLine($"{passed + failed} tests, {passed} passed, {failed} failed in {total.ElapsedMilliseconds} ms");
        return failed == 0 ? 0 : 1;
    }
}
