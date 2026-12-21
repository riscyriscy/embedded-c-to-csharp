using System.Buffers.Binary;

namespace Fidus.FirmwareTools;

/// <summary>Modbus RTU framing: a unit address, a function code, a body and a CRC-16
/// sent low byte first.</summary>
public static class ModbusRtu
{
    /// <summary>CRC-16/MODBUS: reflected polynomial 0xA001, start value 0xFFFF.
    /// It is not the CCITT CRC of the rest of this book.</summary>
    public static ushort Crc(ReadOnlySpan<byte> data)
    {
        ushort crc = 0xFFFF;
        foreach (byte b in data)
        {
            crc ^= b;
            for (int bit = 0; bit < 8; bit++)
            {
                crc = (crc & 1) != 0 ? (ushort)((crc >> 1) ^ 0xA001) : (ushort)(crc >> 1);
            }
        }
        return crc;
    }

    /// <summary>Function 0x03, read holding registers: eight bytes on the wire.</summary>
    public static byte[] ReadHoldingRegisters(byte unit, ushort start, ushort count)
    {
        var frame = new byte[8];
        frame[0] = unit;
        frame[1] = 0x03;
        BinaryPrimitives.WriteUInt16BigEndian(frame.AsSpan(2), start);
        BinaryPrimitives.WriteUInt16BigEndian(frame.AsSpan(4), count);
        BinaryPrimitives.WriteUInt16LittleEndian(frame.AsSpan(6), Crc(frame.AsSpan(0, 6)));
        return frame;
    }

    /// <summary>Checks the CRC of a whole frame.</summary>
    public static bool HasValidCrc(ReadOnlySpan<byte> frame)
    {
        ushort sent = BinaryPrimitives.ReadUInt16LittleEndian(frame[^2..]);
        return frame.Length >= 4 && Crc(frame[..^2]) == sent;
    }

    /// <summary>Reads the registers of a function 0x03 response. Values are big-endian.</summary>
    public static bool TryReadRegisters(ReadOnlySpan<byte> response, out ushort[] values)
    {
        values = [];
        if (!HasValidCrc(response) || response.Length < 5 || response[1] != 0x03)
        {
            return false;
        }
        int bytes = response[2];
        if (bytes % 2 != 0 || response.Length != bytes + 5)
        {
            return false;
        }
        values = new ushort[bytes / 2];
        for (int i = 0; i < values.Length; i++)
        {
            values[i] = BinaryPrimitives.ReadUInt16BigEndian(response[(3 + (2 * i))..]);
        }
        return true;
    }
}
