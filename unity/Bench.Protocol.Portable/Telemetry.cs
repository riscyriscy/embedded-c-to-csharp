using System;
using System.Buffers.Binary;

namespace Bench.Protocol.Portable
{
    public readonly struct Telemetry
    {
        public const int WireSize = 9;

        public double UptimeSeconds { get; }
        public double TemperatureC { get; }
        public double SupplyV { get; }
        public byte Status { get; }

        public Telemetry(double uptimeSeconds, double temperatureC, double supplyV, byte status)
        {
            UptimeSeconds = uptimeSeconds;
            TemperatureC = temperatureC;
            SupplyV = supplyV;
            Status = status;
        }

        public static Telemetry Parse(ReadOnlySpan<byte> p)
        {
            if (p.Length != WireSize)
            {
                throw new ArgumentException("telemetry payload must be 9 bytes");
            }
            return new Telemetry(
                BinaryPrimitives.ReadUInt32LittleEndian(p) / 1000.0,
                BinaryPrimitives.ReadInt16LittleEndian(p.Slice(4)) / 100.0,
                BinaryPrimitives.ReadUInt16LittleEndian(p.Slice(6)) / 1000.0,
                p[8]);
        }
    }
}
