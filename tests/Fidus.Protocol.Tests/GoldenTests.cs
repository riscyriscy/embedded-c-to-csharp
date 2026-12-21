using Fidus.TestKit;

namespace Fidus.Protocol.Tests;

/// <summary>A golden test compares output with a file that a person has reviewed. When the output changes on
/// purpose, the reviewer updates the file and the diff shows exactly what changed on the wire.</summary>
public class GoldenTests
{
    [Fact]
    public void Telemetry_frame_matches_the_reviewed_bytes()
    {
        string golden = File.ReadLines(Path.Combine(Vectors.Dir, "golden_telemetry_frame.txt"))
            .Single(l => l.Length > 0 && l[0] != '#');

        var payload = new byte[Telemetry.WireSize];
        new Telemetry(TimeSpan.FromMilliseconds(1000), 25.87, 3.300, TelemetryStatus.OverTemp).WriteTo(payload);
        var raw = new byte[Frame.MaxRawSize];
        int rawLen = new Frame(MessageType.Telemetry, 5, payload).WriteTo(raw);
        var wire = new byte[Cobs.MaxEncodedLength(rawLen) + 1];
        int n = Cobs.Encode(raw.AsSpan(0, rawLen), wire);
        wire[n++] = 0x00;

        Assert.Equal(golden, Convert.ToHexString(wire.AsSpan(0, n)));
    }

    [Fact]
    public void Golden_bytes_decode_back_to_the_sample()
    {
        string golden = File.ReadLines(Path.Combine(Vectors.Dir, "golden_telemetry_frame.txt"))
            .Single(l => l.Length > 0 && l[0] != '#');
        byte[] wire = Convert.FromHexString(golden);
        var raw = new byte[Frame.MaxRawSize];

        Assert.True(Cobs.TryDecode(wire.AsSpan(0, wire.Length - 1), raw, out int n));
        Assert.Equal(FrameError.None, Frame.TryParse(raw.AsSpan(0, n), out Frame frame));
        Telemetry t = Telemetry.Parse(frame.Payload.Span);
        Assert.Equal(25.87, t.TemperatureC, 1e-9);
        Assert.Equal(TelemetryStatus.OverTemp, t.Status);
    }
}
