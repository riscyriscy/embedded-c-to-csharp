using System.Text.Json;
using Bench.TestKit;
using TestRig;

namespace Bench.Protocol.Tests;

/// <summary>The test rig's decisions, checked without a device, a serial port or a real clock.</summary>
public class RigTests
{
    private static readonly IReadOnlyDictionary<string, string> NoTools = new Dictionary<string, string>();

    /// <summary>Encodes telemetry samples into the bytes a device would send, one COBS frame each.</summary>
    private static byte[] Wire(IEnumerable<Telemetry> samples, int corruptEvery = 0)
    {
        using var ms = new MemoryStream();
        var raw = new byte[Frame.MaxRawSize];
        var enc = new byte[Cobs.MaxEncodedLength(Frame.MaxRawSize)];
        var payload = new byte[Telemetry.WireSize];
        byte seq = 0;
        foreach (Telemetry t in samples)
        {
            t.WriteTo(payload);
            int n = new Frame(MessageType.Telemetry, seq, payload).WriteTo(raw);
            if (corruptEvery > 0 && seq % corruptEvery == corruptEvery - 1)
            {
                raw[5] ^= 0x40;
            }
            int m = Cobs.Encode(raw.AsSpan(0, n), enc);
            ms.Write(enc, 0, m);
            ms.WriteByte(0x00);
            seq++;
        }
        return ms.ToArray();
    }

    private static IEnumerable<Telemetry> Samples(int count, double tempC, double supplyV = 3.3) =>
        Enumerable.Range(0, count).Select(i =>
            new Telemetry(TimeSpan.FromMilliseconds(100 * (i + 1)), tempC, supplyV, TelemetryStatus.None));

    private static Task<RigReport> RunAsync(Stream wire, TimeProvider? time = null, RigLimits? limits = null) =>
        RigRunner.RunAsync(wire, TimeSpan.FromSeconds(30), limits ?? RigLimits.Default,
                           time ?? new FakeTimeProvider(), NoTools, CancellationToken.None);

    [Fact]
    public async Task Clean_samples_pass()
    {
        RigReport r = await RunAsync(new MemoryStream(Wire(Samples(20, 25.0))));
        Assert.Equal("pass", r.Verdict);
        Assert.Equal(20, r.Samples);
        Assert.Equal(25.0, r.TempMeanC, 0.001);
        Assert.Empty(r.Failures);
    }

    [Fact]
    public async Task A_temperature_above_the_limit_fails_and_says_why()
    {
        RigReport r = await RunAsync(new MemoryStream(Wire(Samples(20, 45.0))));
        Assert.Equal("fail", r.Verdict);
        Assert.Equal(1, r.Failures.Count);
        Assert.True(r.Failures[0].Contains("temperature", StringComparison.Ordinal), r.Failures[0]);
    }

    [Fact]
    public async Task Corrupted_frames_are_counted_and_a_few_do_not_fail_the_run()
    {
        RigReport r = await RunAsync(new MemoryStream(Wire(Samples(28, 25.0), corruptEvery: 7)));
        Assert.Equal(4, r.BadCrcFrames);
        Assert.Equal(24, r.GoodFrames);
        Assert.Equal("pass", r.Verdict);
    }

    [Fact]
    public async Task Too_many_bad_frames_fail_the_run()
    {
        RigReport r = await RunAsync(new MemoryStream(Wire(Samples(20, 25.0), corruptEvery: 2)));
        Assert.Equal("fail", r.Verdict);
        Assert.True(r.Failures.Any(f => f.Contains("frames were bad", StringComparison.Ordinal)), "no bad-frame failure");
    }

    /// <summary>A wire that never delivers a byte and never ends, like a board that has stopped talking.</summary>
    private sealed class SilentWire : Stream
    {
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken ct = default)
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, ct);
            return 0;
        }
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }

    [Fact]
    public async Task A_silent_board_fails_when_the_thirty_seconds_are_up_and_not_before()
    {
        var time = new FakeTimeProvider();
        Task<RigReport> run = RunAsync(new SilentWire(), time);

        time.Advance(TimeSpan.FromSeconds(29));
        await Task.Delay(50);                                   // a wrongly early finish would show itself here
        Assert.False(run.IsCompleted, "the run ended before its time was up");

        time.Advance(TimeSpan.FromSeconds(1));
        RigReport r = await run.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal("fail", r.Verdict);
        Assert.Equal(0, r.Samples);
    }

    [Fact]
    public async Task The_report_serialises_in_camel_case_with_the_verdict_first()
    {
        RigReport r = await RunAsync(new MemoryStream(Wire(Samples(12, 25.0))));
        string json = JsonSerializer.Serialize(r, RigJson.Default.RigReport);
        Assert.True(json.TrimStart().StartsWith("{\n  \"verdict\": \"pass\"", StringComparison.Ordinal)
                    || json.TrimStart().StartsWith("{\r\n  \"verdict\": \"pass\"", StringComparison.Ordinal), json);
        RigReport? back = JsonSerializer.Deserialize(json, RigJson.Default.RigReport);
        Assert.Equal(r.Samples, back!.Samples);
    }

    [Fact]
    public async Task A_missing_tool_is_reported_as_not_found_and_does_not_throw()
    {
        string text = await ToolVersions.FirstLineAsync("no-such-tool-xyz", ["--version"], TimeSpan.FromSeconds(5), CancellationToken.None);
        Assert.Equal("not found", text);
    }
}
