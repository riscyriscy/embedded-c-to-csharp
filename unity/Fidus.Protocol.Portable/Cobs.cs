using System;

namespace Fidus.Protocol.Portable
{
    public static class Cobs
    {
        public static int MaxEncodedLength(int length) => length + (length / 254) + 1;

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
                src.Slice(read, dataLength).CopyTo(dst.Slice(written));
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
}
