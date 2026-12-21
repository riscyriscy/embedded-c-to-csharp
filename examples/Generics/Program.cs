using System.Numerics;

// 1. A generic method with a constraint: the C++ template<typename T> with a concept.
Console.WriteLine("-- generic method with a constraint");
Console.WriteLine($"Clamp(15, 0, 10) = {Clamp(15, 0, 10)}, "
    + $"Clamp(-2.5, -1.0, 1.0) = {Clamp(-2.5, -1.0, 1.0)}, "
    + $"Clamp(\"m\", \"a\", \"f\") = {Clamp("m", "a", "f")}");

// 2. Generic math: one Sum for every numeric type. The byte sum wraps like uint8_t arithmetic.
Console.WriteLine("-- generic math");
Console.WriteLine($"Sum<int> = {Sum<int>([100, 200, 300])}, "
    + $"Sum<double> = {Sum<double>([0.5, 0.25])}, "
    + $"Sum<byte> = {Sum<byte>([200, 100])}");

// 3. A generic class: a fixed-capacity ring buffer of any element type.
Console.WriteLine("-- generic class");
var ring = new Ring<int>(4);
for (int i = 1; i <= 6; i++)
{
    ring.Push(i);
}
string held = string.Join(", ", ring.ToArray());
Console.WriteLine($"Ring<int> after pushing 1..6 holds [{held}], dropped {ring.Dropped}");
bool different = typeof(Ring<int>) != typeof(Ring<byte>);
Console.WriteLine($"Ring<int> and Ring<byte> are different types: {different}");

// 4. Boxing: a generic list stores ints inline, a list of object boxes each one.
Console.WriteLine("-- the cost of a type argument");
const int Count = 1000;
var typed = new List<int>(Count);
var boxed = new List<object>(Count);
long before = GC.GetAllocatedBytesForCurrentThread();
for (int i = 0; i < Count; i++)
{
    typed.Add(i);
}
long typedBytes = GC.GetAllocatedBytesForCurrentThread() - before;
before = GC.GetAllocatedBytesForCurrentThread();
for (int i = 0; i < Count; i++)
{
    boxed.Add(i);
}
long boxedBytes = GC.GetAllocatedBytesForCurrentThread() - before;
Console.WriteLine($"1000 ints: List<int> allocated {typedBytes} bytes, "
    + $"List<object> allocated {boxedBytes} bytes");

// 5. Delegates and lambdas: function pointers that can carry a captured value.
Console.WriteLine("-- delegates, lambdas and events");
Func<int, int> scale = x => x * 10;                  // like int (*scale)(int)
Action<string> log = text => Console.WriteLine($"log: {text}");
log($"scale(4) = {scale(4)}");

int offset = 5;
Func<int, int> shift = x => x + offset;              // the lambda captures offset by reference
offset = 100;
Console.WriteLine($"captured variable: shift(1) = {shift(1)} because offset "
    + $"changed to {offset} after the lambda was made");

var shared = new List<Func<int>>();
for (int i = 0; i < 3; i++)
{
    shared.Add(() => i);          // 'for' has one variable: every lambda sees its last value
}
var perPass = new List<Func<int>>();
foreach (int i in new[] { 0, 1, 2 })
{
    perPass.Add(() => i);         // 'foreach' makes a new variable on each pass
}
string fromFor = string.Join(", ", shared.Select(f => f()));
string fromForeach = string.Join(", ", perPass.Select(f => f()));
Console.WriteLine($"for loop captures: {fromFor}; foreach captures: {fromForeach}");

var sensor = new Sensor();
sensor.Alarm += (_, e) => log($"alarm at {e.Celsius:F1} C");   // an event holds delegates
sensor.Feed([25.0, 31.5, 36.2, 29.9, 38.0]);

static T Clamp<T>(T value, T low, T high) where T : IComparable<T>
{
    if (value.CompareTo(low) < 0)
    {
        return low;
    }
    return value.CompareTo(high) > 0 ? high : value;
}

static T Sum<T>(ReadOnlySpan<T> values) where T : INumber<T>
{
    T total = T.Zero;
    foreach (T v in values)
    {
        total += v;
    }
    return total;
}

internal sealed class Ring<T>(int capacity)
{
    private readonly T[] _items = new T[capacity];
    private int _head;
    private int _count;

    public int Dropped { get; private set; }

    public void Push(T item)
    {
        _items[(_head + _count) % _items.Length] = item;
        if (_count == _items.Length)
        {
            _head = (_head + 1) % _items.Length;     // full: drop the oldest
            Dropped++;
        }
        else
        {
            _count++;
        }
    }

    public T[] ToArray()
    {
        var copy = new T[_count];
        for (int i = 0; i < _count; i++)
        {
            copy[i] = _items[(_head + i) % _items.Length];
        }
        return copy;
    }
}

internal sealed class AlarmEventArgs(double celsius) : EventArgs
{
    public double Celsius { get; } = celsius;
}

internal sealed class Sensor
{
    public event EventHandler<AlarmEventArgs>? Alarm;

    public void Feed(double[] readings)
    {
        foreach (double t in readings)
        {
            if (t > 35.0)
            {
                Alarm?.Invoke(this, new AlarmEventArgs(t));
            }
        }
    }
}
