using System.Net;
using System.Net.Sockets;
using System.Threading.Channels;
using Bench.Protocol;
using Bench.Protocol.Link;

namespace FrameTool;

internal static class Modes
{
    /// <summary>Reader, bounded queue and printer wired together. Returns when the stream ends or ct fires.</summary>
    public static async Task<int> ReadAsync(Stream wire, TextWriter output, CancellationToken ct)
    {
        var stats = new LinkStats();
        // Bounded queue between "driver" and "application", like xQueueCreate(32, sizeof(frame)).
        // The callback runs for every frame that a full queue throws away.
        var frames = Channel.CreateBounded<Frame>(new BoundedChannelOptions(32)
        {
            SingleReader = true,
            SingleWriter = true,
            FullMode = BoundedChannelFullMode.DropOldest,
        }, _ => stats.CountDropped());

        Task reader = FrameReader.PumpAsync(wire, frames.Writer, stats, ct);
        Task consumer = TelemetryPrinter.RunAsync(frames.Reader, output, ct);
        try
        {
            await Task.WhenAll(reader, consumer);
        }
        catch (OperationCanceledException)
        {
            // timeout or Ctrl+C: fall through and report what arrived
        }
        await output.WriteLineAsync($"good={stats.Good} bad_crc={stats.BadCrc} malformed={stats.Malformed} "
                                    + $"dropped={stats.Dropped}");
        return 0;
    }

    public static async Task<int> ServeAsync(int port)
    {
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var listener = new TcpListener(IPAddress.Loopback, port);
        listener.Start();
        Console.WriteLine($"serving telemetry on 127.0.0.1:{port}");
        try
        {
            using TcpClient client = await listener.AcceptTcpClientAsync(stop.Token);
            await new SimulatedDevice(TimeSpan.FromMilliseconds(100)).RunAsync(client.GetStream(), stop.Token);
        }
        catch (OperationCanceledException)
        {
        }
        catch (IOException)
        {
            Console.WriteLine("client disconnected");   // broken pipe when the viewer closes
        }
        finally
        {
            listener.Stop();
        }
        return 0;
    }

    /// <summary>Opens /dev/ttyUSB0 or one end of a pty pair as a Stream. The port must already be in raw mode
    /// (stty raw -echo, or socat's "raw,echo=0"): .NET does not configure the line discipline.</summary>
    public static Stream OpenCharacterDevice(string path) => new PortStream(path);
}
