using System.Threading.Channels;

namespace Bench.Protocol.Link;

/// <summary>Byte stream in, validated frames out: the "driver task" of the host tool.</summary>
public static class FrameReader
{
    public static async Task PumpAsync(Stream wire, ChannelWriter<Frame> output, LinkStats stats,
                                       CancellationToken ct)
    {
        var rx = new byte[4096];
        var pending = new byte[Cobs.MaxEncodedLength(Frame.MaxRawSize)];
        var decoded = new byte[Frame.MaxRawSize];
        int pendingLen = 0;

        try
        {
            while (true)
            {
                int n = await wire.ReadAsync(rx, ct);
                if (n == 0)
                {
                    break;                                           // other end closed
                }

                // Index loop: a Span over rx could not live across the await below
                for (int i = 0; i < n; i++)
                {
                    byte b = rx[i];
                    if (b != 0x00)
                    {
                        if (pendingLen < pending.Length) { pending[pendingLen++] = b; }
                        else { pendingLen = 0; stats.CountMalformed(); }   // overrun: resync
                        continue;
                    }

                    if (pendingLen > 0)
                    {
                        // A view, not a copy: the await ends before pending is written again
                        await HandleFrameAsync(pending.AsMemory(0, pendingLen), decoded,
                                               output, stats, ct);
                    }
                    pendingLen = 0;
                }
            }
        }
        finally
        {
            output.TryComplete();                              // lets the consumer's loop end
        }
    }

    private static async ValueTask HandleFrameAsync(ReadOnlyMemory<byte> encoded,
        byte[] decoded, ChannelWriter<Frame> output, LinkStats stats, CancellationToken ct)
    {
        if (!Cobs.TryDecode(encoded.Span, decoded, out int len))
        {
            stats.CountMalformed();
            return;
        }
        switch (Frame.TryParse(decoded.AsSpan(0, len), out Frame frame))
        {
            case FrameError.None when frame.Type == MessageType.Telemetry
                                      && frame.Payload.Length != Telemetry.WireSize:
                stats.CountMalformed();      // a good CRC does not make the payload the right size
                break;
            case FrameError.None:
                stats.CountGood();
                await output.WriteAsync(frame, ct);
                break;
            case FrameError.BadCrc:
                stats.CountBadCrc();
                break;
            default:
                stats.CountMalformed();
                break;
        }
    }
}
