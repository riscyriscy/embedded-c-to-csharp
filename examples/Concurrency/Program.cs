using System.Diagnostics;
using System.Threading.Channels;

string mode = args.Length > 0 ? args[0] : "all";
if (mode is "all" or "queue") { await QueueDemo.RunAsync(); }
if (mode is "all" or "semaphore") { await SemaphoreDemo.RunAsync(); }
if (mode is "all" or "interlocked") { InterlockedDemo.Run(); }
if (mode is "all" or "cancel") { await CancelDemo.RunAsync(); }
if (mode is "all" or "jitter") { await JitterDemo.RunAsync(); }
return 0;

// xQueueCreate(8, sizeof(int)) with a slow consumer: what each FullMode does
static class QueueDemo
{
    public static async Task RunAsync()
    {
        foreach (BoundedChannelFullMode mode in new[] { BoundedChannelFullMode.DropOldest, BoundedChannelFullMode.DropWrite })
        {
            var ch = Channel.CreateBounded<int>(new BoundedChannelOptions(8) { FullMode = mode });
            for (int i = 1; i <= 20; i++)
            {
                ch.Writer.TryWrite(i);                  // never blocks in the Drop modes
            }
            ch.Writer.Complete();
            var kept = new List<int>();
            await foreach (int v in ch.Reader.ReadAllAsync())
            {
                kept.Add(v);
            }
            Console.WriteLine($"{mode,-10} kept {string.Join(",", kept)}");
        }

        var wait = Channel.CreateBounded<int>(new BoundedChannelOptions(2));   // default FullMode.Wait
        Console.WriteLine($"Wait: TryWrite 1..3 -> {wait.Writer.TryWrite(1)} {wait.Writer.TryWrite(2)} {wait.Writer.TryWrite(3)}");
        ValueTask blocked = wait.Writer.WriteAsync(3);
        Console.WriteLine($"Wait: WriteAsync(3) completed immediately: {blocked.IsCompleted}");
        await wait.Reader.ReadAsync();
        await blocked;
        Console.WriteLine("Wait: WriteAsync(3) completed after one read");
    }
}

// A counting semaphore limiting parallel access, like xSemaphoreCreateCounting(2, 2)
static class SemaphoreDemo
{
    public static async Task RunAsync()
    {
        using var sem = new SemaphoreSlim(2, 2);
        int active = 0, peak = 0;
        var workers = Enumerable.Range(0, 8).Select(async _ =>
        {
            await sem.WaitAsync();
            try
            {
                int now = Interlocked.Increment(ref active);
                int seen;
                while (now > (seen = Volatile.Read(ref peak)) && Interlocked.CompareExchange(ref peak, now, seen) != seen) { }
                await Task.Delay(10);
                Interlocked.Decrement(ref active);
            }
            finally
            {
                sem.Release();
            }
        });
        await Task.WhenAll(workers);
        Console.WriteLine($"semaphore(2): 8 workers, peak concurrency {peak}");
    }
}

static class InterlockedDemo
{
    public static void Run()
    {
        int plain = 0, atomic = 0;
        Parallel.For(0, 1_000_000, _ =>
        {
            plain++;                                    // read-modify-write: three steps, races
            Interlocked.Increment(ref atomic);
        });
        Console.WriteLine($"1,000,000 increments: plain={(plain == 1_000_000 ? "exact (lucky)" : "lost " + (1_000_000 - plain))}, Interlocked={atomic}");
    }
}

static class CancelDemo
{
    public static async Task RunAsync()
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));
        var sw = Stopwatch.StartNew();
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(10), cts.Token);   // would block a FreeRTOS task for 10 s
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine($"Task.Delay(10 s) cancelled after {sw.ElapsedMilliseconds} ms");
        }
    }
}

// vTaskDelayUntil at 10 ms on a desktop OS: how far apart do consecutive ticks arrive?
static class JitterDemo
{
    public static async Task RunAsync()
    {
        const int ticks = 500;
        var period = TimeSpan.FromMilliseconds(10);
        var gaps = new List<double>();
        using var timer = new PeriodicTimer(period);
        long last = Stopwatch.GetTimestamp();
        for (int i = 0; i < ticks && await timer.WaitForNextTickAsync(); i++)
        {
            long now = Stopwatch.GetTimestamp();
            gaps.Add(Stopwatch.GetElapsedTime(last, now).TotalMilliseconds);
            last = now;
        }
        gaps.RemoveAt(0);                                // the first gap includes timer start-up
        gaps.Sort();
        Console.WriteLine($"PeriodicTimer 10 ms x {gaps.Count}: gap min {gaps[0]:F2} ms, median {gaps[gaps.Count / 2]:F2} ms, " +
                          $"p99 {gaps[(int)(gaps.Count * 0.99)]:F2} ms, max {gaps[^1]:F2} ms");
    }
}
