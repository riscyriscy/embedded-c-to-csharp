using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace Fidus.FirmwareTools;

/// <summary>A run of bytes at one address. Touching records merge into one segment.</summary>
public sealed record HexSegment(uint Address, ReadOnlyMemory<byte> Data)
{
    public uint EndAddress => Address + (uint)Data.Length;
}

/// <summary>The memory contents that an Intel HEX file describes.</summary>
public sealed class HexImage
{
    internal HexImage(List<HexSegment> segments, uint? startAddress)
    {
        Segments = segments;
        StartAddress = startAddress;
    }

    public IReadOnlyList<HexSegment> Segments { get; }

    public uint? StartAddress { get; }

    public int TotalBytes => Segments.Sum(s => s.Data.Length);

    /// <summary>Lays the segments out from the lowest to the highest address, like
    /// objcopy -O binary, with a fill byte in the gaps.</summary>
    public byte[] Flatten(byte fill = 0xFF)
    {
        if (Segments.Count == 0)
        {
            return [];
        }
        uint low = Segments[0].Address;
        var image = new byte[Segments[^1].EndAddress - low];
        Array.Fill(image, fill);
        foreach (HexSegment s in Segments)
        {
            s.Data.Span.CopyTo(image.AsSpan((int)(s.Address - low)));
        }
        return image;
    }
}

/// <summary>Reads the text format that most firmware toolchains write: one record per line,
/// each with a checksum.</summary>
public static class IntelHex
{
    public static bool TryParse(
        string text, [NotNullWhen(true)] out HexImage? image, out string error)
    {
        image = null;
        var pieces = new List<(uint Address, byte[] Data)>();
        uint baseAddress = 0;
        uint? start = null;
        bool sawEnd = false;
        int lineNumber = 0;

        foreach (string raw in text.Split('\n'))
        {
            lineNumber++;
            string line = raw.Trim();
            if (line.Length == 0)
            {
                continue;
            }
            if (sawEnd)
            {
                error = $"line {lineNumber}: data after the end-of-file record";
                return false;
            }
            if (line[0] != ':' || line.Length < 11 || (line.Length - 1) % 2 != 0)
            {
                error = $"line {lineNumber}: not an Intel HEX record";
                return false;
            }
            byte[] rec;
            try
            {
                rec = Convert.FromHexString(line.AsSpan(1));
            }
            catch (FormatException)
            {
                error = $"line {lineNumber}: a character is not a hexadecimal digit";
                return false;
            }
            int count = rec[0];
            if (rec.Length != count + 5)
            {
                error = $"line {lineNumber}: length byte {count} does not match the record size";
                return false;
            }
            int sum = 0;
            foreach (byte b in rec)
            {
                sum += b;
            }
            if ((sum & 0xFF) != 0)
            {
                error = $"line {lineNumber}: checksum error";
                return false;
            }

            ushort offset = (ushort)((rec[1] << 8) | rec[2]);
            ReadOnlySpan<byte> data = rec.AsSpan(4, count);
            switch (rec[3])
            {
                case 0x00:
                    pieces.Add((baseAddress + offset, data.ToArray()));
                    break;
                case 0x01:
                    sawEnd = true;
                    break;
                case 0x02 when count == 2:
                    baseAddress = (uint)((data[0] << 8) | data[1]) << 4;
                    break;
                case 0x04 when count == 2:
                    baseAddress = (uint)((data[0] << 8) | data[1]) << 16;
                    break;
                case 0x03 when count == 4:
                    start = ((uint)((data[0] << 8) | data[1]) << 4)
                          + (uint)((data[2] << 8) | data[3]);
                    break;
                case 0x05 when count == 4:
                    start = (uint)((data[0] << 24) | (data[1] << 16) | (data[2] << 8) | data[3]);
                    break;
                default:
                    error = $"line {lineNumber}: record type {rec[3]:X2} with "
                          + $"{count} data bytes is not supported";
                    return false;
            }
        }

        if (!sawEnd)
        {
            error = "no end-of-file record";
            return false;
        }

        pieces.Sort((a, b) => a.Address.CompareTo(b.Address));
        var segments = new List<HexSegment>();
        foreach ((uint address, byte[] data) in pieces)
        {
            if (segments.Count > 0 && address < segments[^1].EndAddress)
            {
                error = $"records overlap at 0x{address:X8}";
                return false;
            }
            if (segments.Count > 0 && address == segments[^1].EndAddress)
            {
                HexSegment previous = segments[^1];
                byte[] joined = [.. previous.Data.ToArray(), .. data];
                segments[^1] = new HexSegment(previous.Address, joined);
            }
            else
            {
                segments.Add(new HexSegment(address, data));
            }
        }
        image = new HexImage(segments, start);
        error = string.Empty;
        return true;
    }

    /// <summary>Writes one data record. The checksum is the two's complement of the sum of
    /// the other bytes.</summary>
    public static string DataRecord(ushort offset, ReadOnlySpan<byte> data)
    {
        var rec = new byte[data.Length + 4];
        rec[0] = (byte)data.Length;
        rec[1] = (byte)(offset >> 8);
        rec[2] = (byte)offset;
        data.CopyTo(rec.AsSpan(4));
        int sum = 0;
        foreach (byte b in rec)
        {
            sum += b;
        }
        string checksum = ((-sum) & 0xFF).ToString("X2", CultureInfo.InvariantCulture);
        return ":" + Convert.ToHexString(rec) + checksum;
    }
}
