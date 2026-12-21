using System.Globalization;

// ---- Rounding: Math.Round defaults to "half to even", C's round()/lround() go away from zero ----
Console.WriteLine("value   Math.Round  ToEven  AwayFromZero");
foreach (double v in new[] { 0.5, 1.5, 2.5, 12.5, -2.5 })
{
    Console.WriteLine($"{v,5}   {Math.Round(v),10}  {Math.Round(v, MidpointRounding.ToEven),6}  {Math.Round(v, MidpointRounding.AwayFromZero),12}");
}

// ---- Float to integer conversion: C# truncates, and out-of-range is not undefined behaviour ----
Console.WriteLine($"(int)3.99 = {(int)3.99}, (int)-3.99 = {(int)-3.99}");
double huge = 1e20, notANumber = double.NaN;      // variables: a constant out of range is a compile error
Console.WriteLine($"(int)1e20 = {(int)huge}, (int)NaN = {(int)notANumber}");
Console.WriteLine($"(byte)300 unchecked = {unchecked((byte)300)}");

// ---- Promotion: byte + byte is int, as in C ----
byte x = 200, y = 100;
var sum = x + y;                                    // int
byte wrapped = (byte)(x + y);                       // explicit narrowing
Console.WriteLine($"200 + 100 as {sum.GetType().Name} = {sum}, cast to byte = {wrapped}");

// ---- Shifts: the count is masked to 5 bits for int, 6 for long ----
int one = 1;
int count = 33;
Console.WriteLine($"1 << 33 = {one << count}  (count masked to {count & 31})");
Console.WriteLine($"-16 >> 2 = {-16 >> 2}, -16 >>> 2 = {-16 >>> 2}");

// ---- Bit operations on named flags and BitOperations ----
uint word = 0b_0000_0000_0000_0000_0001_0000_0000_0100;
Console.WriteLine($"popcount = {System.Numerics.BitOperations.PopCount(word)}, " +
                  $"trailing zeros = {System.Numerics.BitOperations.TrailingZeroCount(word)}, " +
                  $"log2 = {System.Numerics.BitOperations.Log2(word)}");
Console.WriteLine($"rotl(0x80000001, 4) = 0x{System.Numerics.BitOperations.RotateLeft(0x80000001u, 4):X8}");

// ---- Formatting depends on the culture unless told otherwise ----
double temp = 25.31;
foreach (string name in new[] { "en-US", "de-DE" })
{
    var culture = new CultureInfo(name);
    Console.WriteLine($"{name}: {temp.ToString("F2", culture)}   parse \"25,31\": {double.TryParse("25,31", NumberStyles.Float, culture, out double p)} {p}");
}
Console.WriteLine($"invariant: {temp.ToString("F2", CultureInfo.InvariantCulture)}");

// ---- Time: Stopwatch for intervals, TimeProvider for anything a test must control ----
long t0 = TimeProvider.System.GetTimestamp();
Thread.Sleep(20);
TimeSpan elapsed = TimeProvider.System.GetElapsedTime(t0);
Console.WriteLine($"slept about 20 ms, measured {(elapsed.TotalMilliseconds >= 19 ? "at least 19" : "under 19")} ms");

// ---- float versus double and decimal ----
Console.WriteLine($"0.1f + 0.2f == 0.3f: {0.1f + 0.2f == 0.3f}; 0.1 + 0.2 == 0.3: {0.1 + 0.2 == 0.3}; 0.1m + 0.2m == 0.3m: {0.1m + 0.2m == 0.3m}");
Console.WriteLine($"int.MaxValue + 1 = {unchecked(int.MaxValue + 1)}; sizeof(long) = {sizeof(long)}, IntPtr.Size = {IntPtr.Size}");
