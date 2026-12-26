using Bench.TestKit;

namespace Bench.Protocol.Tests;

public class FrameTests
{
    private static byte[] Raw(Frame f)
    {
        var buf = new byte[Frame.MaxRawSize];
        int n = f.WriteTo(buf);
        return buf.AsSpan(0, n).ToArray();
    }

    [Fact]
    public void Round_trips_a_frame()
    {
        var frame = new Frame(MessageType.SetRate, 7, new byte[] { 1, 2, 3 });
        Assert.Equal(FrameError.None, Frame.TryParse(Raw(frame), out Frame parsed));
        Assert.Equal(MessageType.SetRate, parsed.Type);
        Assert.Equal((byte)7, parsed.Sequence);
        Assert.Equal(frame.Payload.Span, parsed.Payload.Span);
    }

    [Fact]
    public void Layout_is_type_seq_len_payload_crc()
    {
        byte[] raw = Raw(new Frame(MessageType.Ping, 5, new byte[] { 0xAA }));
        Assert.Equal(new byte[] { 0x01, 0x05, 0x01, 0x00, 0xAA }, raw[..5]);
        Assert.Equal(7, raw.Length);
        Assert.Equal(Crc16.Compute(raw.AsSpan(0, 5)), (ushort)(raw[5] | raw[6] << 8));
    }

    [Fact]
    public void Detects_a_flipped_payload_bit()
    {
        byte[] raw = Raw(new Frame(MessageType.Telemetry, 1, new byte[9]));
        raw[5] ^= 0x40;
        Assert.Equal(FrameError.BadCrc, Frame.TryParse(raw, out _));
    }

    [Fact]
    public void Detects_a_wrong_length_field()
    {
        byte[] raw = Raw(new Frame(MessageType.Telemetry, 1, new byte[9]));
        raw[2]++;
        Assert.Equal(FrameError.LengthMismatch, Frame.TryParse(raw, out _));
    }

    [Fact]
    public void Rejects_bytes_after_the_crc()
    {
        byte[] raw = Raw(new Frame(MessageType.Ping, 1, new byte[] { 0xAA }));
        byte[] padded = [.. raw, 0x00];                      // the length field no longer matches the input
        Assert.Equal(FrameError.LengthMismatch, Frame.TryParse(padded, out _));
    }

    [Fact]
    public void Rejects_input_shorter_than_header_plus_crc()
    {
        Assert.Equal(FrameError.TooShort, Frame.TryParse(new byte[5], out _));
    }

    [Fact]
    public void Record_struct_equality_compares_fields_but_payload_by_reference()
    {
        var payload = new byte[] { 1 };
        var a = new Frame(MessageType.Ping, 0, payload);
        var b = new Frame(MessageType.Ping, 0, payload);
        var c = new Frame(MessageType.Ping, 0, new byte[] { 1 });
        Assert.True(a == b);
        Assert.False(a == c);          // same bytes, different array: ReadOnlyMemory compares by reference
    }
}
