namespace Fidus.Protocol.Link;

/// <summary>Counters shared between the reader task and whoever prints them.</summary>
public sealed class LinkStats
{
    private long _good, _badCrc, _malformed;

    public long Good => Interlocked.Read(ref _good);
    public long BadCrc => Interlocked.Read(ref _badCrc);
    public long Malformed => Interlocked.Read(ref _malformed);

    public void CountGood() => Interlocked.Increment(ref _good);
    public void CountBadCrc() => Interlocked.Increment(ref _badCrc);
    public void CountMalformed() => Interlocked.Increment(ref _malformed);
}
