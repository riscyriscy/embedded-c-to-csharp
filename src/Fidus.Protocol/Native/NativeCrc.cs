using System.Runtime.InteropServices;

namespace Fidus.Protocol.Native;

/// <summary>Calls crc16_ccitt() in libcrc16.so / crc16.dll, built by native/CMakeLists.txt.</summary>
public static partial class NativeCrc
{
    // Source-generated marshalling: no runtime reflection, Native AOT friendly.
    // "crc16" is probed as libcrc16.so, libcrc16.dylib or crc16.dll next to the app.
    [LibraryImport("crc16", EntryPoint = "crc16_ccitt")]
    private static partial ushort crc16_ccitt(ReadOnlySpan<byte> data, nuint len);

    static NativeCrc() => NativeResolver.Install();

    public static ushort Compute(ReadOnlySpan<byte> data) => crc16_ccitt(data, (nuint)data.Length);
}
