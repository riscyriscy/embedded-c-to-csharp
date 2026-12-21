using System.Globalization;
using System.IO.Pipes;
using System.Text.Json;
using Fidus.Protocol.Link;
using TestRig;

// Usage: TestRig [--seconds N] [--out report.json] [--max-temp C]
double seconds = 3.0;
string? outPath = null;
RigLimits limits = RigLimits.Default;

for (int i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--seconds" when i + 1 < args.Length:
            seconds = double.Parse(args[++i], CultureInfo.InvariantCulture);
            break;
        case "--out" when i + 1 < args.Length:
            outPath = args[++i];
            break;
        case "--max-temp" when i + 1 < args.Length:
            limits = limits with { MaxTempC = double.Parse(args[++i], CultureInfo.InvariantCulture) };
            break;
        default:
            Console.Error.WriteLine($"unknown or incomplete argument: {args[i]}");
            return 2;
    }
}

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; cts.Cancel(); };

IReadOnlyDictionary<string, string> tools = await ToolVersions.CollectAsync(cts.Token);

// The device end is the simulator; replace these two lines with a SerialPort stream or a PortStream for a real board.
using var deviceEnd = new AnonymousPipeServerStream(PipeDirection.Out);
using var hostEnd = new AnonymousPipeClientStream(PipeDirection.In, deviceEnd.ClientSafePipeHandle);
using var deviceStop = new CancellationTokenSource();
Task device = new SimulatedDevice(TimeSpan.FromMilliseconds(100)).RunAsync(deviceEnd, deviceStop.Token);

RigReport report = await RigRunner.RunAsync(hostEnd, TimeSpan.FromSeconds(seconds), limits, TimeProvider.System, tools, cts.Token);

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
