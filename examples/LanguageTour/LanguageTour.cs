// ---- Value types vs reference types: the biggest mental shift from C ----
var a = new PointS(1, 2);
var b = a;                    // struct: copied, like assigning a C struct
b.X = 99;
var c = new PointC(1, 2);
var d = c;                    // class: both names refer to ONE heap object
d.X = 99;
Console.WriteLine($"struct a.X={a.X}, class c.X={c.X}");          // 1, 99

// ---- Integer overflow is silent by default, like C ----
byte counter = 255;
counter++;                                                       // wraps to 0
Console.WriteLine($"wrapped: {counter}");
try { checked { counter = (byte)(counter - 1); } }              // opt-in trap
catch (OverflowException) { Console.WriteLine("checked arithmetic caught underflow"); }

// ---- Pattern matching on a byte header (switch expression + list pattern) ----
byte[] header = [0xA5, 0x10, 0x04];
string kind = header switch
{
    [0xA5, 0x01, ..] => "ping",
    [0xA5, 0x10, var len] when len <= 8 => $"telemetry, {len} bytes",
    [0xA5, ..] => "unknown type",
    _ => "bad sync byte",
};
Console.WriteLine(kind);

// ---- C# 14: 'field' keyword, validation without a hand-written backing field ----
var ch = new AdcChannel { Gain = 4 };
try { ch.Gain = 3; } catch (ArgumentOutOfRangeException e) { Console.WriteLine(e.ParamName + " rejected 3"); }

// ---- Locking: System.Threading.Lock (C# 13+) instead of lock(object) ----
var stats = new Stats();
Parallel.For(0, 10_000, _ => stats.Add(1));
Console.WriteLine($"total={stats.Total}");

// ---- Deterministic cleanup: 'using' calls Dispose at end of scope (RAII-like) ----
using (var port = new FakePort("ttyUSB0"))
{
    port.Write("hello");
}                                                                // Dispose runs here

struct PointS(int x, int y) { public int X = x; public int Y = y; }
sealed class PointC(int x, int y) { public int X = x; public int Y = y; }

sealed class AdcChannel
{
    public int Gain
    {
        get;
        set => field = value is 1 or 2 or 4 or 8
             ? value
             : throw new ArgumentOutOfRangeException(nameof(Gain));
    } = 1;
}

sealed class Stats
{
    private readonly Lock _lock = new();
    private long _total;
    public void Add(long n) { lock (_lock) { _total += n; } }
    public long Total { get { lock (_lock) { return _total; } } }
}

sealed class FakePort(string name) : IDisposable
{
    public void Write(string s) => Console.WriteLine($"{name} <- {s}");
    public void Dispose() => Console.WriteLine($"{name} closed");
}
