using System.Buffers.Binary;
using System.Runtime.InteropServices;

namespace Fidus.Protocol;

[Flags]
public enum TelemetryStatus : byte
{
    None = 0,
    OverTemp = 1 << 0,
    UnderVoltage = 1 << 1,
    SensorFault = 1 << 2,
}

/// <summary>Byte-for-byte mirror of telemetry_t in native/telemetry.h.</summary>
[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct TelemetryWire
{
    public uint TimestampMs;
    public short TemperatureCdeg;
    public ushort SupplyMv;
    public TelemetryStatus Status;
}

/// <summary>The decoded, engineering-units view the rest of the tool works with.</summary>
public readonly record struct Telemetry(TimeSpan Uptime, double TemperatureC, double SupplyV,
                                        TelemetryStatus Status)
{
    public const int WireSize = 9;

    /// <summary>Endian-explicit, field by field: correct on any host.</summary>
    public static Telemetry Parse(ReadOnlySpan<byte> p)
    {
        if (p.Length != WireSize)
        {
            throw new ArgumentException($"telemetry payload must be {WireSize} bytes, got {p.Length}");
        }
        return new Telemetry(
            TimeSpan.FromMilliseconds(BinaryPrimitives.ReadUInt32LittleEndian(p)),
            BinaryPrimitives.ReadInt16LittleEndian(p[4..]) / 100.0,
            BinaryPrimitives.ReadUInt16LittleEndian(p[6..]) / 1000.0,
            (TelemetryStatus)p[8]);
    }

    /// <summary>Overlay the packed struct on the bytes, like casting a pointer in C.
    /// Only correct on little-endian hosts: it does no byte swapping.</summary>
    public static Telemetry ParseOverlay(ReadOnlySpan<byte> p)
    {
        TelemetryWire w = MemoryMarshal.Read<TelemetryWire>(p);
        return new Telemetry(TimeSpan.FromMilliseconds(w.TimestampMs), w.TemperatureCdeg / 100.0,
                             w.SupplyMv / 1000.0, w.Status);
    }

    public void WriteTo(Span<byte> dst)
    {
        BinaryPrimitives.WriteUInt32LittleEndian(dst, (uint)Uptime.TotalMilliseconds);
        BinaryPrimitives.WriteInt16LittleEndian(dst[4..], (short)Math.Round(TemperatureC * 100, MidpointRounding.AwayFromZero));
        BinaryPrimitives.WriteUInt16LittleEndian(dst[6..], (ushort)Math.Round(SupplyV * 1000, MidpointRounding.AwayFromZero));
        dst[8] = (byte)Status;
    }
}
