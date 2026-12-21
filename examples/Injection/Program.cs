// Dependency injection without a container: the class asks for what it needs in its
// constructor, and one place, the composition root, decides what to hand over.
// In C this is the table of function pointers and the context pointer of Chapter 12.

// Composition root 1: a test or a simulation. Everything is scripted.
var uart = new ScriptedUart("xPyPz");
var log = new ListLog();
var clock = new FixedClock(new DateTimeOffset(2026, 12, 10, 8, 30, 0, TimeSpan.Zero));
var responder = new PingResponder(uart, clock, log);
responder.Poll();
Console.WriteLine($"simulated: wrote \"{uart.Written}\", log has {log.Lines.Count} lines");
foreach (string line in log.Lines)
{
    Console.WriteLine($"  {line}");
}

// Composition root 2: the real thing. Same class, other parts. Here the UART is still scripted,
// because no hardware is attached, but the clock and the log are the real ones.
var live = new PingResponder(new ScriptedUart("P"), TimeProvider.System, new ConsoleLog());
live.Poll();

// The parts that vary are interfaces. The class never calls DateTime.UtcNow or
// Console.WriteLine itself, so a test can supply a fixed time and read back the log.
internal interface IUart
{
    bool TryRead(out byte value);

    void Write(byte value);
}

internal interface ILog
{
    void Info(string message, DateTimeOffset at);
}

internal sealed class PingResponder(IUart uart, TimeProvider clock, ILog log)
{
    public void Poll()
    {
        while (uart.TryRead(out byte b))
        {
            if (b == (byte)'P')
            {
                foreach (char c in "PONG")
                {
                    uart.Write((byte)c);
                }
                log.Info("replied to PING", clock.GetUtcNow());
            }
        }
    }
}

internal sealed class ScriptedUart(string input) : IUart
{
    private int _next;
    private readonly System.Text.StringBuilder _out = new();

    public string Written => _out.ToString();

    public bool TryRead(out byte value)
    {
        if (_next < input.Length)
        {
            value = (byte)input[_next++];
            return true;
        }
        value = 0;
        return false;
    }

    public void Write(byte value) => _out.Append((char)value);
}

internal sealed class FixedClock(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}

internal sealed class ListLog : ILog
{
    public List<string> Lines { get; } = [];

    public void Info(string message, DateTimeOffset at) => Lines.Add($"{at:HH:mm:ss} {message}");
}

internal sealed class ConsoleLog : ILog
{
    public void Info(string message, DateTimeOffset at) =>
        Console.WriteLine($"live log: {message}");
}
