using System.Diagnostics;
using System.Runtime;
using Bench.Protocol;
using Bench.Protocol.Native;

Console.WriteLine($"runtime {Environment.Version}, {RuntimeInformation()} , server GC {GCSettings.IsServerGC}, latency mode {GCSettings.LatencyMode}");

// Build one realistic frame: 9-byte telemetry, framed and COBS-encoded
var payload = new byte[Telemetry.WireSize];
new Telemetry(TimeSpan.FromSeconds(12.3), 25.31, 3.3, TelemetryStatus.None).WriteTo(payload);
var raw = new byte[Frame.MaxRawSize];
int rawLen = new Frame(MessageType.Telemetry, 1, payload).WriteTo(raw);
var enc = new byte[Cobs.MaxEncodedLength(Frame.MaxRawSize)];
int encLen = Cobs.Encode(raw.AsSpan(0, rawLen), enc);
var dec = new byte[Frame.MaxRawSize];

const int N = 2_000_000;

// ---- 1. Time per operation, Stopwatch loop (not BenchmarkDotNet: see the text for the difference) ----
Time("Crc16.Compute (managed, table)   ", N, () => Crc16.Compute(payload));
Time("NativeCrc.Compute (P/Invoke)     ", N, () => NativeCrc.Compute(payload));
Time("NativeCrc.Compute, empty input    ", N, () => NativeCrc.Compute([]));
Time("Cobs.Encode                      ", N, () => Cobs.Encode(raw.AsSpan(0, rawLen), enc));
Time("Cobs.TryDecode                   ", N, () => Cobs.TryDecode(enc.AsSpan(0, encLen), dec, out _));
Time("Frame.TryParse (copies payload)  ", N, () => Frame.TryParse(raw.AsSpan(0, rawLen), out _));
Time("Telemetry.Parse                  ", N, () => Telemetry.Parse(payload));
Time("Telemetry.ParseOverlay           ", N, () => Telemetry.ParseOverlay(payload));

// ---- 2. Allocation and collections: the same work written two ways ----
Console.WriteLine();
GC.Collect();
Report("span-based decode, 1,000,000 frames", () =>
{
    for (int i = 0; i < 1_000_000; i++)
    {
        Cobs.TryDecode(enc.AsSpan(0, encLen), dec, out int n);
        Frame.TryParse(dec.AsSpan(0, n), out _);
    }
});
Report("array-per-frame decode, 1,000,000 frames", () =>
{
    for (int i = 0; i < 1_000_000; i++)
    {
        byte[] copy = enc.AsSpan(0, encLen).ToArray();             // a new array every frame
        byte[] buffer = new byte[Frame.MaxRawSize];                // and a new output buffer
        Cobs.TryDecode(copy, buffer, out int n);
        Frame.TryParse(buffer.AsSpan(0, n).ToArray(), out _);
    }
});

// ---- 3. Pause time ----
Console.WriteLine();
GC.Collect();
TimeSpan pauseBefore = GC.GetTotalPauseDuration();
int g0 = GC.CollectionCount(0);
var keep = new List<byte[]>();
var sw = Stopwatch.StartNew();
for (int i = 0; i < 3_000_000; i++)
{
    var junk = new byte[64];
    if (i % 100_000 == 0) { keep.Add(junk); }
    else { GC.KeepAlive(junk); }
}
Console.WriteLine($"3,000,000 x 64-byte arrays: {sw.ElapsedMilliseconds} ms, gen0 collections {GC.CollectionCount(0) - g0}, " +
                  $"total GC pause {(GC.GetTotalPauseDuration() - pauseBefore).TotalMilliseconds:F2} ms");

// ---- 4. Asking for no GC at all during a critical section ----
bool ok = GC.TryStartNoGCRegion(16 * 1024 * 1024);
long a0 = GC.GetAllocatedBytesForCurrentThread();
int c0 = GC.CollectionCount(0);
var sink = new byte[16][];                                    // stored, so the JIT cannot drop the allocation
for (int i = 0; i < 100_000; i++) { sink[i & 15] = new byte[64]; }
Console.WriteLine($"NoGC region granted: {ok}, allocated {(GC.GetAllocatedBytesForCurrentThread() - a0) / 1024} KiB, collections inside: {GC.CollectionCount(0) - c0}");
if (GCSettings.LatencyMode == GCLatencyMode.NoGCRegion) { GC.EndNoGCRegion(); }

static string RuntimeInformation() => System.Runtime.InteropServices.RuntimeInformation.RuntimeIdentifier;

static void Time(string name, int n, Action action)
{
    for (int i = 0; i < 100_000; i++) { action(); }           // warm up: tiered JIT promotes hot methods
    var sw = Stopwatch.StartNew();
    for (int i = 0; i < n; i++) { action(); }
    Console.WriteLine($"{name} {sw.Elapsed.TotalMilliseconds * 1e6 / n,7:F1} ns/call");
}

static void Report(string name, Action action)
{
    int g0 = GC.CollectionCount(0);
    long bytes = GC.GetAllocatedBytesForCurrentThread();
    var sw = Stopwatch.StartNew();
    action();
    Console.WriteLine($"{name}: {sw.ElapsedMilliseconds} ms, allocated {(GC.GetAllocatedBytesForCurrentThread() - bytes) / (1024 * 1024)} MiB, gen0 collections {GC.CollectionCount(0) - g0}");
}
