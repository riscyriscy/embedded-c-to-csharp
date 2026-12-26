using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;

namespace Bench.Protocol.Native;

/// <summary>Owns one native cmd_parser_t. The SafeHandle guarantees cmd_parser_destroy() runs once.</summary>
internal sealed class CmdParserHandle : SafeHandle
{
    public CmdParserHandle() : base(0, ownsHandle: true) { }
    public override bool IsInvalid => handle == 0;

    protected override bool ReleaseHandle()
    {
        CmdNative.Destroy(handle);
        return true;
    }
}

/// <summary>Mirror of cmd_hal_t in native/cmdparser.h: four C function pointers.</summary>
[StructLayout(LayoutKind.Sequential)]
internal unsafe struct CmdHal
{
    public delegate* unmanaged<nint, byte*, int> UartRead;
    public delegate* unmanaged<nint, byte*, nuint, void> UartWrite;
    public delegate* unmanaged<nint, uint> Millis;
    public delegate* unmanaged<nint, short> TempCdeg;
}

internal static partial class CmdNative
{
    [LibraryImport("cmdparser", EntryPoint = "cmd_parser_create")]
    internal static partial CmdParserHandle Create(in CmdHal hal, nint ctx);

    [LibraryImport("cmdparser", EntryPoint = "cmd_parser_destroy")]
    internal static partial void Destroy(nint parser);

    [LibraryImport("cmdparser", EntryPoint = "cmd_parser_poll")]
    internal static partial void Poll(CmdParserHandle parser);

    [LibraryImport("cmdparser", EntryPoint = "cmd_parser_rate_hz")]
    internal static partial ushort RateHz(CmdParserHandle parser);
}

/// <summary>The C command parser, driven from C# against an IBoard.</summary>
public sealed unsafe class CmdParser : IDisposable
{
    private readonly CmdParserHandle _handle;
    private readonly IBoard _board;
    private readonly GCHandle _self;
    private Exception? _callbackError;

    static CmdParser() => NativeResolver.Install();

    public CmdParser(IBoard board)
    {
        _board = board;
        // C gets this as the opaque ctx pointer and hands it back in every callback.
        _self = GCHandle.Alloc(this);

        var hal = new CmdHal
        {
            UartRead = &UartRead,
            UartWrite = &UartWrite,
            Millis = &Millis,
            TempCdeg = &TempCdeg,
        };
        _handle = CmdNative.Create(in hal, GCHandle.ToIntPtr(_self));
        if (_handle.IsInvalid)
        {
            _self.Free();
            throw new InvalidOperationException("cmd_parser_create returned NULL");
        }
    }

    public ushort RateHz => CmdNative.RateHz(_handle);

    /// <summary>Runs cmd_parser_poll(). An exception thrown by the board inside a callback is
    /// re-thrown here, after C has returned, because it must never unwind through C frames.</summary>
    public void Poll()
    {
        CmdNative.Poll(_handle);
        if (_callbackError is { } error)
        {
            _callbackError = null;
            ExceptionDispatchInfo.Capture(error).Throw();   // keeps the stack trace
        }
    }

    public void Dispose()
    {
        _handle.Dispose();
        if (_self.IsAllocated)
        {
            _self.Free();
        }
    }

    private static CmdParser From(nint ctx) => (CmdParser)GCHandle.FromIntPtr(ctx).Target!;

    [UnmanagedCallersOnly]
    private static int UartRead(nint ctx, byte* value)
    {
        CmdParser self = From(ctx);
        try
        {
            if (self._board.TryReadByte(out byte b))
            {
                *value = b;
                return 1;
            }
        }
        catch (Exception e)
        {
            self._callbackError ??= e;
        }
        return 0;
    }

    [UnmanagedCallersOnly]
    private static void UartWrite(nint ctx, byte* data, nuint len)
    {
        CmdParser self = From(ctx);
        try
        {
            self._board.Write(new ReadOnlySpan<byte>(data, (int)len));
        }
        catch (Exception e)
        {
            self._callbackError ??= e;
        }
    }

    [UnmanagedCallersOnly]
    private static uint Millis(nint ctx)
    {
        CmdParser self = From(ctx);
        try { return self._board.Millis(); }
        catch (Exception e) { self._callbackError ??= e; return 0; }
    }

    [UnmanagedCallersOnly]
    private static short TempCdeg(nint ctx)
    {
        CmdParser self = From(ctx);
        try { return self._board.TemperatureCentidegrees(); }
        catch (Exception e) { self._callbackError ??= e; return 0; }
    }
}
