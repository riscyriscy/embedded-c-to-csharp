namespace Bench.Protocol.Link;

/// <summary>Counters shared between the reader task and whoever prints them.</summary>
public sealed class LinkStats
{
    private long _good, _badCrc, _malformed, _dropped;

    public long Good => Interlocked.Read(ref _good);
    public long BadCrc => Interlocked.Read(ref _badCrc);
    public long Malformed => Interlocked.Read(ref _malformed);
    public long Dropped => Interlocked.Read(ref _dropped);       // good frames a full queue threw away

    public void CountGood() => Interlocked.Increment(ref _good);
    public void CountBadCrc() => Interlocked.Increment(ref _badCrc);
    public void CountMalformed() => Interlocked.Increment(ref _malformed);
    public void CountDropped() => Interlocked.Increment(ref _dropped);
}
