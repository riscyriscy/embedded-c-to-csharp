using System.Buffers.Binary;

namespace Fidus.FirmwareTools;

/// <summary>One CAN frame as Linux SocketCAN delivers it: the 16-byte struct can_frame.</summary>
public readonly record struct CanFrame(
    uint Id, bool Extended, bool Remote, bool Error, byte[] Data);

public static class SocketCan
{
    public const int FrameSize = 16;

    private const uint ExtendedFlag = 0x8000_0000;
    private const uint RemoteFlag = 0x4000_0000;
    private const uint ErrorFlag = 0x2000_0000;

    /// <summary>The can_id field has the byte order of the host, so this reader assumes
    /// a little-endian machine.</summary>
    public static bool TryParse(ReadOnlySpan<byte> raw, out CanFrame frame)
    {
        frame = default;
        if (raw.Length != FrameSize || raw[4] > 8)
        {
            return false;
        }
        uint canId = BinaryPrimitives.ReadUInt32LittleEndian(raw);
        bool extended = (canId & ExtendedFlag) != 0;
        uint id = canId & (extended ? 0x1FFF_FFFFu : 0x7FFu);
        bool remote = (canId & RemoteFlag) != 0;
        bool error = (canId & ErrorFlag) != 0;
        frame = new CanFrame(id, extended, remote, error, raw.Slice(8, raw[4]).ToArray());
        return true;
    }

    public static byte[] Build(uint id, bool extended, ReadOnlySpan<byte> data)
    {
        var raw = new byte[FrameSize];
        BinaryPrimitives.WriteUInt32LittleEndian(raw, extended ? id | ExtendedFlag : id);
        raw[4] = (byte)data.Length;
        data.CopyTo(raw.AsSpan(8));
        return raw;
    }
}
