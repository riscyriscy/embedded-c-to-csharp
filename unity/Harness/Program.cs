using System;
using System.Globalization;
using System.Threading;
using Bench.Protocol.Portable;

namespace Harness
{
    internal static class Program
    {
        private static int Main(string[] args)
        {
            int port = args.Length > 0 ? int.Parse(args[0], CultureInfo.InvariantCulture) : 5555;
            using (var client = new TelemetryClient("127.0.0.1", port))
            {
                client.Start();
                int frames = 0, samples = 0;
                var deadline = DateTime.UtcNow.AddSeconds(3);
                while (DateTime.UtcNow < deadline)
                {
                    // What a MonoBehaviour's Update() would do: drain whatever arrived since last frame
                    while (client.TryDequeue(out Telemetry t))
                    {
                        samples++;
                        if (samples % 5 == 1)
                        {
                            Console.WriteLine(FormattableString.Invariant($"sample {samples}: {t.UptimeSeconds:F1} s, {t.TemperatureC:F2} C, {t.SupplyV:F3} V"));
                        }
                    }
                    frames++;
                    Thread.Sleep(16);                    // about 60 "frames" per second
                }
                Console.WriteLine($"{frames} frames, {samples} samples, good={client.Good} bad={client.Bad}");
            }
            return 0;
        }
    }
}
