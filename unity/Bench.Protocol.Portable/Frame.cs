using System;
using System.Buffers.Binary;

namespace Bench.Protocol.Portable
{
    public readonly struct Frame
    {
        public const int HeaderSize = 4;
        public const int CrcSize = 2;
        public const int MaxRawSize = HeaderSize + 256 + CrcSize;

        public byte Type { get; }
        public byte Sequence { get; }
        public byte[] Payload { get; }

        public Frame(byte type, byte sequence, byte[] payload)
        {
            Type = type;
            Sequence = sequence;
            Payload = payload;
        }

        /// <summary>0 = ok, 1 = too short, 2 = length mismatch, 3 = bad CRC (same order as FrameError).</summary>
        public static int TryParse(ReadOnlySpan<byte> raw, out Frame frame)
        {
            frame = default;
            if (raw.Length < HeaderSize + CrcSize)
            {
                return 1;
            }
            int len = BinaryPrimitives.ReadUInt16LittleEndian(raw.Slice(2));
            if (raw.Length != HeaderSize + len + CrcSize)
            {
                return 2;
            }
            int crcAt = HeaderSize + len;
            if (BinaryPrimitives.ReadUInt16LittleEndian(raw.Slice(crcAt)) != Crc16.Compute(raw.Slice(0, crcAt)))
            {
                return 3;
            }
            frame = new Frame(raw[0], raw[1], raw.Slice(HeaderSize, len).ToArray());
            return 0;
        }
    }
}
