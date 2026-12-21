namespace Fidus.Protocol;

/// <summary>
/// Consistent Overhead Byte Stuffing: removes every 0x00 from a frame so 0x00 can be the
/// delimiter on the wire. Span-based: no allocation, caller owns all buffers.
/// </summary>
public static class Cobs
{
    public static int MaxEncodedLength(int length) => length + (length / 254) + 1;

    public static int Encode(ReadOnlySpan<byte> src, Span<byte> dst)
    {
        int write = 1, codeIndex = 0;
        byte code = 1;

        foreach (byte b in src)
        {
            if (b == 0)
            {
                dst[codeIndex] = code;
                codeIndex = write++;
                code = 1;
                continue;
            }
            dst[write++] = b;
            if (++code == 0xFF)
            {
                dst[codeIndex] = code;
                codeIndex = write++;
                code = 1;
            }
        }
        dst[codeIndex] = code;
        return write;
    }

    /// <summary>
    /// Returns false on malformed input, or when the decoded bytes do not fit in dst, instead of
    /// throwing: this runs once per received frame on data that may be noise.
    /// </summary>
    public static bool TryDecode(ReadOnlySpan<byte> src, Span<byte> dst, out int written)
    {
        written = 0;
        int read = 0;
        while (read < src.Length)
        {
            byte code = src[read++];
            int dataLength = code - 1;
            if (code == 0 || dataLength > src.Length - read)
            {
                return false;
            }
            bool zeroFollows = code < 0xFF && read + dataLength < src.Length;
            if (written + dataLength + (zeroFollows ? 1 : 0) > dst.Length)
            {
                return false;
            }
            src.Slice(read, dataLength).CopyTo(dst[written..]);
            written += dataLength;
            read += dataLength;
            if (zeroFollows)
            {
                dst[written++] = 0;
            }
        }
        return true;
    }
}
