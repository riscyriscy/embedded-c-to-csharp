using Bench.TestKit;

namespace Bench.Protocol.Tests;

/// <summary>The hot paths are span-based so they should not allocate. This measures it instead of trusting
/// the code review. GetAllocatedBytesForCurrentThread counts only this thread, so the tests do not
/// disturb each other.</summary>
public class AllocationTests
{
    private static long Allocated(Action action)
    {
        action();                                              // warm up: JIT and static constructors allocate
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++) { action(); }
        return GC.GetAllocatedBytesForCurrentThread() - before;
    }

    [Fact]
    public void Crc_encode_decode_and_frame_write_allocate_nothing()
    {
        var raw = new byte[Frame.MaxRawSize];
        var enc = new byte[Cobs.MaxEncodedLength(Frame.MaxRawSize)];
        var dec = new byte[Frame.MaxRawSize];
        var payload = new byte[Telemetry.WireSize];
        var frame = new Frame(MessageType.Telemetry, 1, payload);

        Assert.Equal(0L, Allocated(() => Crc16.Compute(payload)));
        Assert.Equal(0L, Allocated(() => frame.WriteTo(raw)));
        int n = frame.WriteTo(raw);
        Assert.Equal(0L, Allocated(() => Cobs.Encode(raw.AsSpan(0, n), enc)));
        int m = Cobs.Encode(raw.AsSpan(0, n), enc);
        Assert.Equal(0L, Allocated(() => Cobs.TryDecode(enc.AsSpan(0, m), dec, out _)));
        Assert.Equal(0L, Allocated(() => Telemetry.Parse(payload)));
    }

    [Fact]
    public void Frame_TryParse_allocates_only_the_payload_copy()
    {
        var raw = new byte[Frame.MaxRawSize];
        int n = new Frame(MessageType.Telemetry, 1, new byte[9]).WriteTo(raw);
        long perCall = Allocated(() => Frame.TryParse(raw.AsSpan(0, n), out _)) / 1000;
        Assert.True(perCall is > 0 and < 64, $"{perCall} bytes per parse");
    }
}
