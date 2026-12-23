using System.Globalization;
using System.IO.Pipes;
using System.Text.Json;
using Fidus.Protocol.Link;
using TestRig;

// Usage: TestRig [--seconds N] [--out report.json] [--max-temp C]
// Exit code: 0 pass, 1 fail, 2 bad command line, 130 cancelled with Ctrl+C
double seconds = 3.0;
string? outPath = null;
RigLimits limits = RigLimits.Default;

for (int i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--seconds" when i + 1 < args.Length
            && TryNumber(args[i + 1], out double wanted) && wanted > 0 && wanted <= 86_400:
            seconds = wanted;
            i++;
            break;
        case "--out" when i + 1 < args.Length:
            outPath = args[++i];
            break;
        case "--max-temp" when i + 1 < args.Length
            && TryNumber(args[i + 1], out double maxTemp):
            limits = limits with { MaxTempC = maxTemp };
            i++;
            break;
        default:
            Console.Error.WriteLine($"unknown, incomplete or invalid argument: {args[i]}");
            return 2;
    }
}

static bool TryNumber(string text, out double value) =>
    double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
    && double.IsFinite(value);

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; cts.Cancel(); };

try
{
    IReadOnlyDictionary<string, string> tools = await ToolVersions.CollectAsync(cts.Token);

    // The device end is the simulator. For a real board, replace these two lines
    // with a SerialPort stream or a PortStream.
    using var deviceEnd = new AnonymousPipeServerStream(PipeDirection.Out);
    using var hostEnd =
        new AnonymousPipeClientStream(PipeDirection.In, deviceEnd.ClientSafePipeHandle);
    using var deviceStop = new CancellationTokenSource();
    Task device = new SimulatedDevice(TimeSpan.FromMilliseconds(100))
        .RunAsync(deviceEnd, deviceStop.Token);

    RigReport report = await RigRunner.RunAsync(
        hostEnd, TimeSpan.FromSeconds(seconds), limits, TimeProvider.System, tools, cts.Token);

    await deviceStop.CancelAsync();
    try { await device; } catch (OperationCanceledException) { }

    string json = JsonSerializer.Serialize(report, RigJson.Default.RigReport);
    if (outPath is null)
    {
        Console.WriteLine(json);
    }
    else
    {
        await File.WriteAllTextAsync(outPath, json + Environment.NewLine, cts.Token);
    }
    Console.WriteLine(string.Create(CultureInfo.InvariantCulture,
        $"{report.Verdict.ToUpperInvariant()}: {report.Samples} samples, {report.Failures.Count} failures"));
    return report.Verdict == "pass" ? 0 : 1;
}
catch (OperationCanceledException) when (cts.IsCancellationRequested)
{
    Console.Error.WriteLine("cancelled");
    return 130;
}
