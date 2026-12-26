using System.Reflection;
using System.Runtime.InteropServices;

namespace Bench.Protocol.Native;

/// <summary>
/// Tells the runtime where the native libraries live. By default [LibraryImport("crc16")] is probed
/// as libcrc16.so next to the app and on the system paths. A build tree puts the libraries
/// elsewhere, so BENCH_NATIVE_DIR can point at that folder.
/// </summary>
internal static class NativeResolver
{
    private static int _installed;

    /// <summary>Safe to call from every wrapper's static constructor: only the first call registers.
    /// (A [ModuleInitializer] would run it automatically, but analyzer CA2255 rightly says that
    /// belongs in applications, not libraries.)</summary>
    internal static void Install()
    {
        if (Interlocked.Exchange(ref _installed, 1) == 0)
        {
            NativeLibrary.SetDllImportResolver(typeof(NativeResolver).Assembly, Resolve);
        }
    }

    private static nint Resolve(string name, Assembly assembly, DllImportSearchPath? searchPath)
    {
        string? dir = Environment.GetEnvironmentVariable("BENCH_NATIVE_DIR");
        if (!string.IsNullOrEmpty(dir))
        {
            string file = OperatingSystem.IsWindows() ? $"{name}.dll"
                        : OperatingSystem.IsMacOS() ? $"lib{name}.dylib" : $"lib{name}.so";
            if (NativeLibrary.TryLoad(Path.Combine(dir, file), out nint handle))
            {
                return handle;
            }
        }
        return 0;   // not ours: fall back to the default probing
    }
}
