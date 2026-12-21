using System.Buffers.Binary;

namespace Fidus.Protocol;

public enum MessageType : byte
{
    Ping = 0x01,
    Pong = 0x02,
    Telemetry = 0x10,
    SetRate = 0x20,
}

public enum FrameError
{
    None,
    TooShort,
    LengthMismatch,
    BadCrc,
}

/// <summary>
/// Raw frame (before COBS): [type u8][seq u8][len u16 LE][payload][crc16 LE over everything before it].
/// A record struct: value semantics, generated equality and ToString, no heap allocation itself.
/// </summary>
public readonly record struct Frame(MessageType Type, byte Sequence, ReadOnlyMemory<byte> Payload)
{
    public const int HeaderSize = 4;
    public const int CrcSize = 2;
    public const int MaxPayload = 256;
    public const int MaxRawSize = HeaderSize + MaxPayload + CrcSize;

    public int WriteTo(Span<byte> dst)
    {
        dst[0] = (byte)Type;
        dst[1] = Sequence;
        BinaryPrimitives.WriteUInt16LittleEndian(dst[2..], (ushort)Payload.Length);
        Payload.Span.CopyTo(dst[HeaderSize..]);

        int n = HeaderSize + Payload.Length;
        BinaryPrimitives.WriteUInt16LittleEndian(dst[n..], Crc16.Compute(dst[..n]));
        return n + CrcSize;
    }

    public static FrameError TryParse(ReadOnlySpan<byte> raw, out Frame frame)
    {
        frame = default;
        if (raw.Length < HeaderSize + CrcSize)
        {
            return FrameError.TooShort;
        }

        int len = BinaryPrimitives.ReadUInt16LittleEndian(raw[2..]);
        if (raw.Length != HeaderSize + len + CrcSize)
        {
            return FrameError.LengthMismatch;
        }

        int crcAt = HeaderSize + len;
        if (BinaryPrimitives.ReadUInt16LittleEndian(raw[crcAt..]) != Crc16.Compute(raw[..crcAt]))
        {
            return FrameError.BadCrc;
        }

        // Copy the payload out: the receive buffer will be reused for the next frame
        frame = new Frame((MessageType)raw[0], raw[1], raw.Slice(HeaderSize, len).ToArray());
        return FrameError.None;
    }
}
