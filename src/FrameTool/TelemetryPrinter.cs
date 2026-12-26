using System.Globalization;
using System.Threading.Channels;
using Bench.Protocol;

namespace FrameTool;

/// <summary>The consumer end of the pipeline. Output goes to a TextWriter, so a test can read it back.</summary>
internal static class TelemetryPrinter
{
    public static async Task RunAsync(ChannelReader<Frame> input, TextWriter output, CancellationToken ct)
    {
        await foreach (Frame frame in input.ReadAllAsync(ct))
        {
            if (frame.Type != MessageType.Telemetry)
            {
                continue;
            }
            await output.WriteLineAsync(Format(frame.Sequence, Telemetry.Parse(frame.Payload.Span)));
        }
    }

    // InvariantCulture: "25.31" on every machine, not "25,31" on a German one
    public static string Format(byte sequence, Telemetry t)
    {
        string flags = t.Status == TelemetryStatus.None ? "" : $" [{t.Status}]";
        return string.Create(CultureInfo.InvariantCulture,
            $"#{sequence,3} {t.Uptime.TotalSeconds,5:F1}s {t.TemperatureC,6:F2} C {t.SupplyV:F3} V{flags}");
    }
}
