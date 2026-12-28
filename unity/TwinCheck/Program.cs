using System;
using System.Globalization;
using Bench.Protocol.Portable;

namespace TwinCheck
{
    internal static class Program
    {
        private static int _checks;
        private static int _failed;

        private static int Main()
        {
            var v = New();
            Check("no sample yet: stale", v.IsStale, "");

            v.Sample(20);
            Check("first sample is shown at once", v.Shown == 20 && !v.IsStale, Text(v.Shown));

            v.Sample(30);
            v.Tick(0.2);
            Check("63 % of a step after one time constant", Math.Abs(v.Shown - 26.3212) < 0.001, Text(v.Shown));

            double slow = StepAt(framesPerSecond: 30);
            double fast = StepAt(framesPerSecond: 144);
            Check("same value after 0.5 s at 30 and 144 frames per second",
                  Math.Abs(slow - fast) < 1e-9, Text(slow) + " and " + Text(fast));

            v = New();
            v.Sample(20);
            v.Sample(30);
            v.Tick(0.9);
            bool before = v.IsStale;
            double held = v.Shown;
            v.Tick(0.2);
            Check("stale after 1 s without a sample", !before && v.IsStale, "");
            Check("value held while stale", v.Shown == held, Text(v.Shown));

            v.Tick(2.0);
            v.Sample(25);
            Check("first sample after a gap is shown at once", v.Shown == 25 && !v.IsStale, Text(v.Shown));

            Allocations();
            Console.WriteLine($"{_checks} checks, {_failed} failed");
            return _failed == 0 ? 0 : 1;
        }

        private static TwinValue New() => new TwinValue(tau: 0.2, staleAfter: 1.0);

        private static double StepAt(int framesPerSecond)
        {
            var v = New();
            v.Sample(20);
            v.Sample(30);
            for (int i = 0; i < framesPerSecond / 2; i++) { v.Tick(1.0 / framesPerSecond); }
            return v.Shown;
        }

        // Ten seconds at 60 frames per second, a sample every 100 ms, the temperature rising 0.5 C/s.
        private static (int Strings, long Bytes) Run(bool format, bool onChangeOnly)
        {
            var v = New();
            string label = null;
            int strings = 0, lastTenths = int.MinValue;
            long start = GC.GetAllocatedBytesForCurrentThread();
            for (int frame = 0; frame < 600; frame++)
            {
                v.Tick(1.0 / 60);
                if (frame % 6 == 0) { v.Sample(25 + 0.5 * frame / 60.0); }
                if (!format) { continue; }
                int tenths = (int)Math.Round(v.Shown * 10);
                if (onChangeOnly && tenths == lastTenths) { continue; }
                lastTenths = tenths;
                label = (tenths / 10.0).ToString("F1", CultureInfo.InvariantCulture);
                strings++;
            }
            long bytes = GC.GetAllocatedBytesForCurrentThread() - start;
            GC.KeepAlive(label);
            // TwinValue itself is one object, made before the count starts.
            return (strings, bytes);
        }

        private static void Allocations()
        {
            Run(true, false);
            Run(true, true);        // first calls set up the formatting tables
            var every = Run(true, false);
            var change = Run(true, true);
            var none = Run(false, false);
            Console.WriteLine($"text every frame:     {every.Strings} strings, {every.Bytes} bytes");
            Console.WriteLine($"text on change only:  {change.Strings} strings, {change.Bytes} bytes");
            Console.WriteLine($"Tick and Sample only: {none.Bytes} bytes");
        }

        private static string Text(double value) => value.ToString("F2", CultureInfo.InvariantCulture);

        private static void Check(string name, bool ok, string detail)
        {
            _checks++;
            if (!ok) { _failed++; }
            Console.WriteLine($"{(ok ? "PASS" : "FAIL")} {name}{(detail.Length > 0 ? ": " + detail : "")}");
        }
    }
}
