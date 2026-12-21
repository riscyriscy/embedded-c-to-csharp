using System.Globalization;
using System.Threading.Channels;
using Fidus.Protocol;
using Fidus.Protocol.Link;

namespace TestRig;

internal static class RigRunner
{
    /// <summary>Reads frames from the wire for the requested time, then judges them against the limits.
    /// The clock is a parameter, so a test can run "30 seconds" in a few milliseconds.</summary>
    public static async Task<RigReport> RunAsync(
        Stream wire,
        TimeSpan duration,
        RigLimits limits,
        TimeProvider time,
        IReadOnlyDictionary<string, string> tools,
        CancellationToken ct)
    {
        DateTimeOffset started = time.GetUtcNow();
        var frames = Channel.CreateUnbounded<Frame>();
        var stats = new LinkStats();
        var samples = new List<Telemetry>();

        using var timeUp = new CancellationTokenSource(duration, time);
        using var either = CancellationTokenSource.CreateLinkedTokenSource(timeUp.Token, ct);

        Task consumer = Task.Run(async () =>
        {
            await foreach (Frame f in frames.Reader.ReadAllAsync(CancellationToken.None))
            {
                if (f.Type == MessageType.Telemetry && f.Payload.Length == Telemetry.WireSize)
                {
                    samples.Add(Telemetry.Parse(f.Payload.Span));
                }
            }
        }, CancellationToken.None);

        try
        {
            await FrameReader.PumpAsync(wire, frames.Writer, stats, either.Token);
        }
        catch (OperationCanceledException)
            when (timeUp.IsCancellationRequested && !ct.IsCancellationRequested)
        {
            // the run time ran out: normal end of a timed run
        }
        await consumer;

        return Judge(started, duration, limits, samples, stats, tools);
    }

    internal static RigReport Judge(
        DateTimeOffset started,
        TimeSpan duration,
        RigLimits limits,
        IReadOnlyList<Telemetry> samples,
        LinkStats stats,
        IReadOnlyDictionary<string, string> tools)
    {
        var failures = new List<string>();
        double tMin = 0, tMax = 0, tMean = 0, vMin = 0, vMax = 0;

        if (samples.Count < limits.MinSamples)
        {
            failures.Add($"only {samples.Count} samples, at least {limits.MinSamples} required");
        }
        if (samples.Count > 0)
        {
            tMin = samples.Min(s => s.TemperatureC);
            tMax = samples.Max(s => s.TemperatureC);
            tMean = samples.Average(s => s.TemperatureC);
            vMin = samples.Min(s => s.SupplyV);
            vMax = samples.Max(s => s.SupplyV);

            if (tMin < limits.MinTempC || tMax > limits.MaxTempC)
            {
                failures.Add(string.Create(CultureInfo.InvariantCulture,
                    $"temperature {tMin:F2} to {tMax:F2} C is outside "
                    + $"{limits.MinTempC:F1} to {limits.MaxTempC:F1} C"));
            }
            if (vMin < limits.MinSupplyV || vMax > limits.MaxSupplyV)
            {
                failures.Add(string.Create(CultureInfo.InvariantCulture,
                    $"supply {vMin:F3} to {vMax:F3} V is outside "
                    + $"{limits.MinSupplyV:F1} to {limits.MaxSupplyV:F1} V"));
            }
        }

        long total = stats.Good + stats.BadCrc + stats.Malformed;
        if (total > 0 && (double)(stats.BadCrc + stats.Malformed) / total > limits.MaxBadFrameRatio)
        {
            failures.Add($"{stats.BadCrc + stats.Malformed} of {total} frames were bad");
        }

        return new RigReport(
            Verdict: failures.Count == 0 ? "pass" : "fail",
            StartedUtc: started.ToString("O", CultureInfo.InvariantCulture),
            RequestedSeconds: duration.TotalSeconds,
            Samples: samples.Count,
            TempMinC: Math.Round(tMin, 2),
            TempMaxC: Math.Round(tMax, 2),
            TempMeanC: Math.Round(tMean, 2),
            SupplyMinV: Math.Round(vMin, 3),
            SupplyMaxV: Math.Round(vMax, 3),
            GoodFrames: stats.Good,
            BadCrcFrames: stats.BadCrc,
            MalformedFrames: stats.Malformed,
            Failures: failures,
            Tools: tools);
    }
}
