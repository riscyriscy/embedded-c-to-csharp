using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net.Sockets;
using System.Threading;

namespace Bench.Protocol.Portable
{
    /// <summary>
    /// Connects to a telemetry source, decodes frames on a background thread and queues the samples.
    /// No Unity types in here: a MonoBehaviour calls TryDequeue from Update(), on the main thread.
    /// </summary>
    public sealed class TelemetryClient : IDisposable
    {
        private readonly string _host;
        private readonly int _port;
        private readonly ConcurrentQueue<Telemetry> _samples = new ConcurrentQueue<Telemetry>();
        private Thread _thread;
        private volatile TcpClient _tcp;
        private volatile bool _stop;
        private long _good, _bad;

        public TelemetryClient(string host, int port)
        {
            _host = host;
            _port = port;
        }

        public long Good => Interlocked.Read(ref _good);
        public long Bad => Interlocked.Read(ref _bad);

        public void Start()
        {
            _thread = new Thread(Run) { IsBackground = true, Name = "TelemetryClient" };
            _thread.Start();
        }

        public bool TryDequeue(out Telemetry sample) => _samples.TryDequeue(out sample);

        private void Run()
        {
            try
            {
                using (var tcp = new TcpClient())
                {
                    _tcp = tcp;                 // so that Dispose can close the socket
                    if (_stop) { return; }
                    tcp.Connect(_host, _port);
                    NetworkStream stream = tcp.GetStream();
                    var rx = new byte[1024];
                    var pending = new byte[Cobs.MaxEncodedLength(Frame.MaxRawSize)];
                    var decoded = new byte[Frame.MaxRawSize];
                    int pendingLen = 0;
                    while (!_stop)
                    {
                        int n = stream.Read(rx, 0, rx.Length);
                        if (n == 0) { break; }
                        for (int i = 0; i < n; i++)
                        {
                            if (rx[i] != 0)
                            {
                                if (pendingLen < pending.Length) { pending[pendingLen++] = rx[i]; }
                                else { pendingLen = 0; Interlocked.Increment(ref _bad); }
                                continue;
                            }
                            if (pendingLen > 0) { HandleFrame(pending, pendingLen, decoded); }
                            pendingLen = 0;
                        }
                    }
                }
            }
            catch (IOException) { }
            catch (SocketException) { }
            catch (InvalidOperationException) { }   // includes ObjectDisposedException
        }

        private void HandleFrame(byte[] pending, int length, byte[] decoded)
        {
            if (Cobs.TryDecode(new ReadOnlySpan<byte>(pending, 0, length), decoded, out int len)
                && Frame.TryParse(new ReadOnlySpan<byte>(decoded, 0, len), out Frame frame) == 0)
            {
                Interlocked.Increment(ref _good);
                if (frame.Type == 0x10 && frame.Payload.Length == Telemetry.WireSize)
                {
                    _samples.Enqueue(Telemetry.Parse(frame.Payload));
                }
            }
            else
            {
                Interlocked.Increment(ref _bad);
            }
        }

        public void Dispose()
        {
            _stop = true;
            _tcp?.Close();                               // ends a Read that is waiting for bytes
            _thread?.Join(TimeSpan.FromSeconds(1));
        }
    }
}
