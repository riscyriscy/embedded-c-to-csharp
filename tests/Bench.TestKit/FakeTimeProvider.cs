namespace Bench.TestKit;

/// <summary>
/// A TimeProvider whose clock only moves when the test calls Advance. Timers created through it (which
/// is how PeriodicTimer, Task.Delay(TimeSpan, TimeProvider) and CancellationTokenSource(TimeSpan, TimeProvider)
/// schedule themselves) fire during Advance, in time order. A cut-down version of the
/// Microsoft.Extensions.TimeProvider.Testing package's FakeTimeProvider.
/// </summary>
public sealed class FakeTimeProvider : TimeProvider
{
    private readonly object _gate = new();
    private readonly List<FakeTimer> _timers = [];
    private DateTimeOffset _utcNow = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private long _ticks;                                   // elapsed since creation, in TimeSpan ticks

    public override DateTimeOffset GetUtcNow() { lock (_gate) { return _utcNow; } }

    public override long GetTimestamp() { lock (_gate) { return _ticks; } }

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = new FakeTimer(this, callback, state);
        timer.Change(dueTime, period);
        lock (_gate) { _timers.Add(timer); }
        return timer;
    }

    public void Advance(TimeSpan delta)
    {
        long target;
        lock (_gate) { target = _ticks + delta.Ticks; }

        while (true)
        {
            FakeTimer? next;
            lock (_gate)
            {
                next = _timers.Where(t => t.Due is not null && t.Due <= target)
                              .OrderBy(t => t.Due).FirstOrDefault();
                if (next is null)
                {
                    _utcNow += TimeSpan.FromTicks(target - _ticks);
                    _ticks = target;
                    return;
                }
                _utcNow += TimeSpan.FromTicks(next.Due!.Value - _ticks);
                _ticks = next.Due!.Value;
            }
            next.Fire();                                   // outside the lock: callbacks run test code
        }
    }

    private sealed class FakeTimer(FakeTimeProvider owner, TimerCallback callback, object? state) : ITimer
    {
        private long _period = Timeout.Infinite;
        public long? Due { get; private set; }

        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            lock (owner._gate)
            {
                Due = dueTime == Timeout.InfiniteTimeSpan ? null : owner._ticks + dueTime.Ticks;
                _period = period == Timeout.InfiniteTimeSpan ? 0 : period.Ticks;
            }
            return true;
        }

        public void Fire()
        {
            lock (owner._gate)
            {
                Due = _period > 0 ? Due + _period : null;
            }
            callback(state);
        }

        public void Dispose()
        {
            lock (owner._gate) { Due = null; owner._timers.Remove(this); }
        }

        public ValueTask DisposeAsync() { Dispose(); return ValueTask.CompletedTask; }
    }
}
