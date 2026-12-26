using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Bench.Protocol;

// ---- 1. Arrays, lists and collection expressions ----
Console.WriteLine("-- lists");
int[] fixedRates = [10, 50, 100, 500];                    // like: const int rates[] = {10, 50, 100, 500};
List<int> rates = [..fixedRates, 1000];                   // spread: copy the array, then add one more
rates.Add(5);
rates.Sort();
Console.WriteLine($"rates: {string.Join(", ", rates)} (count {rates.Count}, capacity {rates.Capacity})");
Console.WriteLine($"index of 100: {rates.BinarySearch(100)}, first above 100: {rates.Find(r => r > 100)}");

// ---- 2. Dictionaries and sets ----
Console.WriteLine("-- dictionaries");
string[] log =
[
    "12.401 WARN  sensor: temperature above limit 34.60",
    "12.512 INFO  link: frame 213 ok",
    "12.613 ERROR link: crc mismatch in frame 214",
    "12.714 INFO  link: frame 215 ok",
    "12.815 ERROR sensor: adc timeout",
    "garbled line without a level",
    "12.916 INFO  link: frame 216 ok",
];
var perLevel = new Dictionary<string, int>(StringComparer.Ordinal);
foreach (LogLine line in log.Select(LogLine.TryParse).OfType<LogLine>())
{
    perLevel[line.Level] = perLevel.GetValueOrDefault(line.Level) + 1;   // first sighting is 0
}
foreach ((string level, int count) in perLevel.OrderBy(kv => kv.Key, StringComparer.Ordinal))
{
    Console.WriteLine($"{level,-5} {count}");
}
Console.WriteLine($"lines that did not parse: {log.Count(l => LogLine.TryParse(l) is null)}");
var parsed = log.Select(LogLine.TryParse).OfType<LogLine>().ToList();
var subsystems = new HashSet<string>(parsed.Select(l => l.Subsystem), StringComparer.Ordinal);
Console.WriteLine($"subsystems: {string.Join(", ", subsystems.Order(StringComparer.Ordinal))}");

// ---- 3. Queue, stack, priority queue ----
Console.WriteLine("-- queue, stack, priority queue");
var q = new Queue<int>([1, 2, 3]);
q.Enqueue(4);
Console.WriteLine($"queue dequeues {q.Dequeue()}, then peeks {q.Peek()}, count {q.Count}");
var undo = new Stack<string>();
undo.Push("RATE 10");
undo.Push("RATE 100");
Console.WriteLine($"stack pops {undo.Pop()}, count {undo.Count}");
var alarms = new PriorityQueue<string, int>();            // smallest priority number first
alarms.Enqueue("fan slow", 3);
alarms.Enqueue("over temperature", 1);
alarms.Enqueue("sensor timeout", 2);
Console.WriteLine($"most urgent: {alarms.Dequeue()}, then {alarms.Dequeue()}");

// ---- 4. LINQ over telemetry samples ----
Console.WriteLine("-- LINQ");
List<Telemetry> samples = Enumerable.Range(1, 12)
    .Select(i => new Telemetry(TimeSpan.FromMilliseconds(100 * i), 25.0 + 10.0 * Math.Sin(0.1 * i * 4),
                               i == 9 ? 3.12 : 3.30, TelemetryStatus.None))
    .ToList();
double lo = samples.Min(s => s.TemperatureC), hi = samples.Max(s => s.TemperatureC);
double mean = samples.Average(s => s.TemperatureC);
Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"min {lo:F2}, max {hi:F2}, mean {mean:F2}"));
var hot = samples.Where(s => s.TemperatureC > 32.0);       // a query: nothing has run yet
int hotBefore = hot.Count();
samples.Add(new Telemetry(TimeSpan.FromMilliseconds(1300), 33.5, 3.3, TelemetryStatus.None));
Console.WriteLine($"hot samples: {hotBefore} on the first run of the query, "
                  + $"{hot.Count()} after one more sample was added");
Console.WriteLine("by whole degree (first four groups):");
foreach (IGrouping<int, Telemetry> g in samples.GroupBy(s => (int)s.TemperatureC).OrderBy(g => g.Key).Take(4))
{
    Console.WriteLine($"  {g.Key} C: {g.Count()} sample(s)");
}
bool anyLow = samples.Any(s => s.SupplyV < 3.2);
bool allAbove = samples.All(s => s.SupplyV > 3.0);
Console.WriteLine($"any under 3.2 V: {anyLow}, all above 3.0 V: {allAbove}");
string sizes = string.Join(" | ", samples.Chunk(5).Select(c => c.Length.ToString(CultureInfo.InvariantCulture)));
Console.WriteLine($"chunks of 5: {sizes}");
double[] diffs = samples.Zip(samples.Skip(1), (a, b) => b.TemperatureC - a.TemperatureC).ToArray();
Console.WriteLine(string.Create(CultureInfo.InvariantCulture,
    $"largest rise between samples {diffs.Max():F2} C, largest fall {diffs.Min():F2} C"));

// ---- 5. Strings and numbers as text ----
Console.WriteLine("-- text");
byte[] payload = [0x04, 0x10, 0x05, 0x09, 0x03, 0xE8, 0x03, 0x01, 0x08];
string spaced = string.Join(' ', payload.Select(b => b.ToString("X2", CultureInfo.InvariantCulture)));
Console.WriteLine($"hex: {Convert.ToHexString(payload)}, spaced: {spaced}");
byte[] back = Convert.FromHexString("A510FF");
Console.WriteLine($"back from hex: {back.Length} bytes, first {back[0]}");
Console.WriteLine(string.Create(CultureInfo.InvariantCulture,
    $"[{25.0:F2}] [{1234567:N0}] [{42,6}] [{42,-6}] [{7:D4}] [0x{255:X4}] [{0.5:P0}]"));
var sb = new StringBuilder();
for (int i = 0; i < 4; i++)
{
    sb.Append(i).Append(i < 3 ? ',' : '\n');
}
Console.Write($"StringBuilder: {sb}");
string text = "caf\u00e9";                    // UTF-16: 4 chars, but UTF-8 needs 5 bytes
Span<byte> utf8 = stackalloc byte[16];
int written = Encoding.UTF8.GetBytes(text, utf8);
bool ascii = text.All(char.IsAscii);
Console.WriteLine($"\"{text}\": {text.Length} chars, {written} bytes in UTF-8, ASCII-only: {ascii}");
ReadOnlySpan<char> csv = "26.00,3.300,OverTemp";
int fields = 0;
foreach (Range r in csv.Split(','))
{
    fields++;
    ReadOnlySpan<char> field = csv[r];
    string kind = double.TryParse(field, NumberStyles.Float, CultureInfo.InvariantCulture, out double v)
        ? string.Create(CultureInfo.InvariantCulture, $"number {v}")
        : $"text {field}";
    Console.WriteLine($"  field {fields}: {kind}");
}
double german = double.Parse("3,5", CultureInfo.GetCultureInfo("de-DE"));
bool invariantOk = double.TryParse("3,5", NumberStyles.Float,
                                   CultureInfo.InvariantCulture, out double invariant);
Console.WriteLine(string.Create(CultureInfo.InvariantCulture,
    $"\"3,5\" in de-DE: {german}. In the invariant culture: ok={invariantOk}, value {invariant}"));

// ---- 6. Enums ----
Console.WriteLine("-- enums");
var status = TelemetryStatus.OverTemp | TelemetryStatus.SensorFault;
var parsedStatus = Enum.Parse<TelemetryStatus>("UnderVoltage, OverTemp");
Console.WriteLine($"{status} = {(byte)status}; has OverTemp: {status.HasFlag(TelemetryStatus.OverTemp)}; "
                  + $"parsed back: {parsedStatus}");
Console.WriteLine($"is 8 a defined status: {Enum.IsDefined((TelemetryStatus)8)}");
// 5 is OverTemp and SensorFault together, a legal value that IsDefined rejects
Console.WriteLine($"is 5 a defined status: {Enum.IsDefined((TelemetryStatus)5)}");
const TelemetryStatus known =
    TelemetryStatus.OverTemp | TelemetryStatus.UnderVoltage | TelemetryStatus.SensorFault;
Console.WriteLine($"only known bits in 5: {((TelemetryStatus)5 & ~known) == 0}, "
    + $"in 8: {((TelemetryStatus)8 & ~known) == 0}");

internal sealed partial record LogLine(string Time, string Level, string Subsystem, string Message)
{
    [GeneratedRegex(@"^(?<time>\d+\.\d+)\s+(?<level>[A-Z]+)\s+(?<sub>\w+):\s+(?<msg>.+)$",
                    RegexOptions.CultureInvariant)]
    private static partial Regex Pattern();

    public static LogLine? TryParse(string line)
    {
        Match m = Pattern().Match(line);
        return m.Success
            ? new LogLine(m.Groups["time"].Value, m.Groups["level"].Value,
                          m.Groups["sub"].Value, m.Groups["msg"].Value)
            : null;
    }
}
