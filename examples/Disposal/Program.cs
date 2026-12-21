using System.Runtime.InteropServices;

// 1. Forgetting `using` compiles and runs. Descriptors on the file are counted in /proc.
static int OpenOn(string file) =>
    Directory.GetFiles("/proc/self/fd").Count(fd => new FileInfo(fd).LinkTarget == file);

string path = Path.Combine(Path.GetTempPath(), "disposal-demo.bin");
File.WriteAllBytes(path, new byte[16]);
LeakFiles(path, 50);
Console.WriteLine($"50 opens without Dispose:   {OpenOn(path)} descriptors open");
GC.Collect();
GC.WaitForPendingFinalizers();
Console.WriteLine($"after a collection:         {OpenOn(path)} descriptors open");
int peak = CloseFiles(path, 50);
Console.WriteLine($"50 opens inside using:      {peak} descriptor open at a time");
File.Delete(path);

// 2. Disposal runs in reverse order of declaration, like the destructors of C++ locals.
Console.WriteLine("-- order");
using (var first = new Tag("first"))
using (var second = new Tag("second"))
{
    Console.WriteLine($"body uses {first.Name} and {second.Name}");
}

// 3. An owner of a disposable is itself disposable. A second Dispose does nothing and a use
//    after Dispose throws.
Console.WriteLine("-- owner");
string file = Path.GetTempFileName();
using (var session = new Session(file))
{
    Console.WriteLine($"read before Dispose: {session.ReadOne()}");
    session.Dispose();
    session.Dispose();
    try { session.ReadOne(); }
    catch (ObjectDisposedException e)
    {
        Console.WriteLine($"read after Dispose: {e.GetType().Name}");
    }
}
File.Delete(file);

// 4. Native memory with a finalizer as the backstop.
Console.WriteLine("-- native memory");
using (var buffer = new NativeBuffer(64))
{
    Console.WriteLine($"buffer of {buffer.Size} bytes in use");
}
Forget();
GC.Collect();
GC.WaitForPendingFinalizers();

// 5. await using calls DisposeAsync, for a resource that must flush with an await.
Console.WriteLine("-- async");
await using (var batch = new Batch())
{
    batch.Add("a");
    batch.Add("b");
    Console.WriteLine("inside the block");
}
Console.WriteLine("after the block");

#if !SHOW_CA2000
#pragma warning disable CA2000
#endif
static void LeakFiles(string path, int count)
{
    for (int i = 0; i < count; i++)
    {
        var stream = new FileStream(path, FileMode.Open, FileAccess.Read);
        stream.ReadByte();
    }
}

static void Forget()
{
    var buffer = new NativeBuffer(32);
    Console.WriteLine($"buffer of {buffer.Size} bytes dropped without Dispose");
}
#pragma warning restore CA2000

static int CloseFiles(string path, int count)
{
    int peak = 0;
    for (int i = 0; i < count; i++)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read);
        stream.ReadByte();
        peak = Math.Max(peak, OpenOn(path));
    }
    return peak;
}

internal sealed class Tag(string name) : IDisposable
{
    public string Name { get; } = name;
    public void Dispose() => Console.WriteLine($"Dispose {Name}");
}

internal sealed class Session : IDisposable
{
    private readonly FileStream _port;
    private readonly CancellationTokenSource _stop = new();
    private bool _disposed;

    public Session(string path)
    {
        File.WriteAllBytes(path, [7, 8, 9]);
        _port = new FileStream(path, FileMode.Open, FileAccess.Read);
    }

    public int ReadOne()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        return _port.ReadByte();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }
        _disposed = true;
        _stop.Cancel();
        _stop.Dispose();
        _port.Dispose();
        Console.WriteLine("Session released its port");
    }
}

internal sealed class NativeBuffer : IDisposable
{
    private nint _memory;

    public NativeBuffer(int size)
    {
        Size = size;
        _memory = Marshal.AllocHGlobal(size);
    }

    public int Size { get; }

    ~NativeBuffer() => Release("finalizer");

    public void Dispose()
    {
        Release("Dispose");
        GC.SuppressFinalize(this);
    }

    private void Release(string caller)
    {
        nint memory = Interlocked.Exchange(ref _memory, 0);
        if (memory != 0)
        {
            Marshal.FreeHGlobal(memory);
            Console.WriteLine($"freed {Size} bytes in {caller}");
        }
    }
}

internal sealed class Batch : IAsyncDisposable
{
    private readonly List<string> _pending = [];

    public void Add(string item) => _pending.Add(item);

    public async ValueTask DisposeAsync()
    {
        await Task.Delay(10);
        Console.WriteLine($"DisposeAsync flushed {_pending.Count} items");
        _pending.Clear();
    }
}
