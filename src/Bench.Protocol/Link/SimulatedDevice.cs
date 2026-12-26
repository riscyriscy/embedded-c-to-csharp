namespace Bench.Protocol.Link;

/// <summary>Stands in for the firmware: writes COBS-framed telemetry to a Stream, the way a
/// serial port's BaseStream would deliver it. Every 7th frame is corrupted on purpose.
/// Time comes from a TimeProvider so a test can drive it without waiting.</summary>
public sealed class SimulatedDevice(TimeSpan period, TimeProvider? time = null)
{
    private readonly TimeProvider _time = time ?? TimeProvider.System;

    public async Task RunAsync(Stream wire, CancellationToken ct)
    {
        var raw = new byte[Frame.MaxRawSize];
        var encoded = new byte[Cobs.MaxEncodedLength(Frame.MaxRawSize) + 1];
        var payload = new byte[Telemetry.WireSize];
        var uptime = TimeSpan.Zero;
        byte seq = 0;

        using var timer = new PeriodicTimer(period, _time);        // like vTaskDelayUntil
        while (await timer.WaitForNextTickAsync(ct))
        {
            uptime += period;
            double temp = 25.0 + 10.0 * Math.Sin(uptime.TotalSeconds);
            var status = temp > 34.0 ? TelemetryStatus.OverTemp : TelemetryStatus.None;
            new Telemetry(uptime, temp, 3.3, status).WriteTo(payload);

            int rawLen = new Frame(MessageType.Telemetry, seq, payload).WriteTo(raw);
            if (seq % 7 == 6)
            {
                raw[5] ^= 0x40;                                     // flip a payload bit: CRC must catch it
            }

            int n = Cobs.Encode(raw.AsSpan(0, rawLen), encoded);
            encoded[n++] = 0x00;                                    // frame delimiter
            await wire.WriteAsync(encoded.AsMemory(0, n), ct);
            await wire.FlushAsync(ct);
            seq++;
        }
    }
}
