namespace Fidus.Protocol.Native;

/// <summary>What the C command parser needs from the hardware, as a C# interface. Production code would
/// implement it over a serial port; a test implements it with a fake.</summary>
public interface IBoard
{
    bool TryReadByte(out byte value);
    void Write(ReadOnlySpan<byte> data);
    uint Millis();
    short TemperatureCentidegrees();
}
