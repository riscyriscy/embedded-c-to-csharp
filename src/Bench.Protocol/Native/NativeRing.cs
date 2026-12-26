using System.Runtime.InteropServices;

namespace Bench.Protocol.Native;

internal sealed class RingHandle : SafeHandle
{
    public RingHandle() : base(0, ownsHandle: true) { }
    public override bool IsInvalid => handle == 0;

    protected override bool ReleaseHandle()
    {
        NativeRingApi.Destroy(handle);
        return true;
    }
}

internal static partial class NativeRingApi
{
    [LibraryImport("ring", EntryPoint = "ring_create")]
    internal static partial RingHandle Create(nuint capacity);

    [LibraryImport("ring", EntryPoint = "ring_destroy")]
    internal static partial void Destroy(nint ring);

    [LibraryImport("ring", EntryPoint = "ring_push")]
    internal static partial int Push(RingHandle ring, byte value);

    [LibraryImport("ring", EntryPoint = "ring_pop")]
    internal static partial int Pop(RingHandle ring, out byte value);

    [LibraryImport("ring", EntryPoint = "ring_size")]
    internal static partial nuint Size(RingHandle ring);
}

/// <summary>A C++ byte ring buffer, used through its C facade.</summary>
public sealed class NativeRing : IDisposable
{
    private readonly RingHandle _handle;

    static NativeRing() => NativeResolver.Install();

    public NativeRing(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        _handle = NativeRingApi.Create((nuint)capacity);
        if (_handle.IsInvalid)
        {
            throw new InvalidOperationException("ring_create returned NULL");
        }
    }

    public int Count => (int)NativeRingApi.Size(_handle);
    public bool TryPush(byte value) => NativeRingApi.Push(_handle, value) != 0;
    public bool TryPop(out byte value) => NativeRingApi.Pop(_handle, out value) != 0;
    public void Dispose() => _handle.Dispose();
}
