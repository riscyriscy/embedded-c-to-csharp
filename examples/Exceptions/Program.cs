using System.Diagnostics;
using System.Globalization;

// 1. A failure the caller expects: return a flag, as a C function returns an error code.
Console.WriteLine("-- expected failure: the Try pattern");
foreach (string text in new[] { "100", "9x", "" })
{
    bool ok = int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture,
        out int rate);
    Console.WriteLine($"\"{text}\" -> ok {ok}, value {rate}");
}

// 2. A failure that makes the operation meaningless: throw, and let a caller decide.
Console.WriteLine("-- unexpected failure: an exception carries the details");
try
{
    SetRate(0);
}
catch (ArgumentOutOfRangeException ex)
{
    Console.WriteLine($"caught {ex.GetType().Name}: parameter {ex.ParamName}, "
        + $"value {ex.ActualValue}");
}

// 3. Filters run first, then the finally blocks, from the inside out.
Console.WriteLine("-- order of filter and finally");
try
{
    Outer();
}
catch (LinkException ex) when (Log($"filter sees '{ex.Message}'"))
{
    Console.WriteLine("catch block runs last");
}

// 4. 'throw;' keeps the original stack trace and 'throw ex;' replaces it.
Console.WriteLine("-- rethrow");
Console.WriteLine($"throw;    keeps the origin in the trace: {Trace(rethrowKeepsStack: true)}");
Console.WriteLine($"throw ex; keeps the origin in the trace: {Trace(rethrowKeepsStack: false)}");

// 5. The price of an exception, against the price of a returned flag.
Console.WriteLine("-- cost of a failed parse");
const int Rounds = 20_000;
int sink = 0;
double tryNs = 0;
double throwNs = 0;
for (int pass = 0; pass < 3; pass++)       // two warm-up passes, then the pass that is reported
{
    var sw = Stopwatch.StartNew();
    for (int i = 0; i < Rounds * 50; i++)
    {
        sink += int.TryParse("9x", NumberStyles.Integer, CultureInfo.InvariantCulture,
            out int v) ? v : 1;
    }
    tryNs = sw.Elapsed.TotalMilliseconds * 1e6 / (Rounds * 50);
    sw.Restart();
    for (int i = 0; i < Rounds; i++)
    {
        try
        {
            sink += int.Parse("9x", CultureInfo.InvariantCulture);
        }
        catch (FormatException)
        {
            sink += 1;
        }
    }
    throwNs = sw.Elapsed.TotalMilliseconds * 1e6 / Rounds;
}
Console.WriteLine($"TryParse {tryNs:F0} ns, Parse with catch {throwNs:F0} ns, "
    + $"ratio {throwNs / tryNs:F0}x (sink {sink})");

// 6. An exception in a task waits in the task until somebody awaits it.
Console.WriteLine("-- exception in a task");
Task failing = Task.Run(static () => throw new LinkException("device went silent"));
try
{
    await failing;
}
catch (LinkException ex)
{
    Console.WriteLine($"surfaced at await: {ex.Message}, task state {failing.Status}");
}

static void SetRate(int hz)
{
    ArgumentOutOfRangeException.ThrowIfLessThan(hz, 1);
    Console.WriteLine($"rate set to {hz} Hz");
}

static bool Log(string text)
{
    Console.WriteLine(text);
    return true;
}

static void Outer()
{
    try
    {
        Middle();
    }
    finally
    {
        Console.WriteLine("finally in Outer");
    }
}

static void Middle()
{
    try
    {
        Inner();
    }
    finally
    {
        Console.WriteLine("finally in Middle");
    }
}

static void Inner() => throw new LinkException("framing error");

static bool Trace(bool rethrowKeepsStack)
{
    try
    {
        try
        {
            Origin();
        }
        catch (LinkException ex)
        {
            if (rethrowKeepsStack)
            {
                throw;
            }
#pragma warning disable CA2200 // the point of the example is to show the difference
            throw ex;
#pragma warning restore CA2200
        }
    }
    catch (LinkException ex)
    {
        return ex.StackTrace?.Contains("Origin", StringComparison.Ordinal) ?? false;
    }
    return false;
}

static void Origin() => throw new LinkException("raised in Origin");

internal sealed class LinkException(string message) : Exception(message);
