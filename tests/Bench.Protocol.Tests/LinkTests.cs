using System.IO.Pipes;
using System.Threading.Channels;
using Bench.Protocol.Link;
using Bench.TestKit;

namespace Bench.Protocol.Tests;

public class LinkTests
{
    private static readonly TimeSpan Period = TimeSpan.FromMilliseconds(100);

    /// <summary>Wraps a stream and releases a semaphore after every completed write, so a test can wait for
    /// "the device has written one frame" without sleeping.</summary>
    private sealed class SignalingStream(Stream inner) : Stream
    {
        public SemaphoreSlim Wrote { get; } = new(0);
        public override async ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken ct = default)
        {
            await inner.WriteAsync(buffer, ct);
            Wrote.Release();
        }
        public override Task FlushAsync(CancellationToken ct) => inner.FlushAsync(ct);
        public override bool CanRead => false;
        public override bool CanSeek => false;
        public override bool CanWrite => true;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush() => inner.Flush();
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }

    private static async Task WaitAsync(SemaphoreSlim s) =>
        Assert.True(await s.WaitAsync(TimeSpan.FromSeconds(5)), "device did not write within 5 s");

    [Fact]
    public async Task Device_writes_nothing_until_time_advances()
    {
        var time = new FakeTimeProvider();
        using var cts = new CancellationTokenSource();
        var wire = new SignalingStream(new MemoryStream());
        Task run = new SimulatedDevice(Period, time).RunAsync(wire, cts.Token);

        time.Advance(TimeSpan.FromMilliseconds(99));
        await Task.Delay(50);                                // give a wrongly firing timer a chance to show itself
        Assert.Equal(0, wire.Wrote.CurrentCount);

        time.Advance(TimeSpan.FromMilliseconds(1));
        await WaitAsync(wire.Wrote);

        cts.Cancel();
        await Assert.ThrowsAsync<OperationCanceledException>(run);
    }

    [Fact]
    public async Task Device_to_reader_pipeline_counts_every_seventh_frame_as_bad_crc()
    {
        var time = new FakeTimeProvider();
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));   // safety net, not part of the test
        using var deviceEnd = new AnonymousPipeServerStream(PipeDirection.Out);
        using var hostEnd = new AnonymousPipeClientStream(PipeDirection.In, deviceEnd.ClientSafePipeHandle);
        var wire = new SignalingStream(deviceEnd);

        var frames = Channel.CreateUnbounded<Frame>();
        var stats = new LinkStats();
        Task device = new SimulatedDevice(Period, time).RunAsync(wire, cts.Token);
        Task reader = FrameReader.PumpAsync(hostEnd, frames.Writer, stats, cts.Token);

        for (int i = 0; i < 14; i++)
        {
            time.Advance(Period);
            await WaitAsync(wire.Wrote);
        }
        await WaitUntilAsync(() => stats.Good + stats.BadCrc + stats.Malformed == 14);

        Assert.Equal(12L, stats.Good);
        Assert.Equal(2L, stats.BadCrc);
        Assert.Equal(0L, stats.Malformed);

        var sequences = new List<byte>();
        while (frames.Reader.TryRead(out Frame f)) { sequences.Add(f.Sequence); }
        Assert.Equal(new byte[] { 0, 1, 2, 3, 4, 5, 7, 8, 9, 10, 11, 12 }, sequences.ToArray());

        cts.Cancel();
        await Assert.ThrowsAsync<OperationCanceledException>(device);
        await Assert.ThrowsAsync<OperationCanceledException>(reader);
    }

    [Fact]
    public async Task Reader_counts_noise_between_delimiters_as_malformed_and_recovers()
    {
        byte[] noise = [0x05, 0x11, 0x22, 0x00];             // code byte promises 4 more bytes, only 2 follow
        var good = new byte[Frame.MaxRawSize];
        int n = new Frame(MessageType.Ping, 3, Array.Empty<byte>()).WriteTo(good);
        var encoded = new byte[Cobs.MaxEncodedLength(n) + 1];
        int m = Cobs.Encode(good.AsSpan(0, n), encoded);
        encoded[m++] = 0;

        var input = new MemoryStream(noise.Concat(encoded.Take(m)).ToArray());
        var frames = Channel.CreateUnbounded<Frame>();
        var stats = new LinkStats();
        await FrameReader.PumpAsync(input, frames.Writer, stats, CancellationToken.None);

        Assert.Equal(1L, stats.Malformed);
        Assert.Equal(1L, stats.Good);
        Assert.True(frames.Reader.TryRead(out Frame f));
        Assert.Equal((byte)3, f.Sequence);
    }

    private static byte[] Encode(Frame frame)
    {
        var raw = new byte[Frame.MaxRawSize];
        int n = frame.WriteTo(raw);
        var encoded = new byte[Cobs.MaxEncodedLength(n) + 1];       // the last byte stays zero
        int m = Cobs.Encode(raw.AsSpan(0, n), encoded);
        return encoded[..(m + 1)];
    }

    [Fact]
    public async Task A_telemetry_frame_of_the_wrong_size_is_counted_as_malformed()
    {
        var input = new MemoryStream(Encode(new Frame(MessageType.Telemetry, 0, new byte[3])));
        var output = new StringWriter();
        await FrameTool.Modes.ReadAsync(input, output, CancellationToken.None);
        Assert.Equal("good=0 bad_crc=0 malformed=1 dropped=0", output.ToString().Trim());
    }

    [Fact]
    public async Task A_full_queue_counts_the_frames_it_drops()
    {
        // A MemoryStream never makes the reader wait, so all 40 frames arrive before the printer starts
        byte[] wire = [.. Enumerable.Range(0, 40).SelectMany(
            i => Encode(new Frame(MessageType.Ping, (byte)i, Array.Empty<byte>())))];
        var output = new StringWriter();
        await FrameTool.Modes.ReadAsync(new MemoryStream(wire), output, CancellationToken.None);
        Assert.Equal("good=40 bad_crc=0 malformed=0 dropped=8", output.ToString().Trim());
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (!condition())
        {
            Assert.True(DateTime.UtcNow < deadline, "condition not reached within 5 s");
            await Task.Delay(1);
        }
    }
}
