using Bench.Protocol.Native;
using Bench.TestKit;

namespace Bench.Protocol.Tests;

public class NativeRingTests
{
    [Fact]
    public void Pops_in_the_order_pushed()
    {
        using var ring = new NativeRing(4);
        foreach (byte b in new byte[] { 1, 2, 3 }) { Assert.True(ring.TryPush(b)); }
        Assert.Equal(3, ring.Count);
        Assert.True(ring.TryPop(out byte first));
        Assert.Equal((byte)1, first);
    }

    [Fact]
    public void Refuses_a_push_when_full_and_a_pop_when_empty()
    {
        using var ring = new NativeRing(2);
        Assert.True(ring.TryPush(10));
        Assert.True(ring.TryPush(11));
        Assert.False(ring.TryPush(12));
        Assert.True(ring.TryPop(out _));
        Assert.True(ring.TryPop(out _));
        Assert.False(ring.TryPop(out _));
    }

    [Fact]
    public void Wraps_around_the_end_of_the_buffer()
    {
        using var ring = new NativeRing(3);
        for (byte i = 0; i < 20; i++)
        {
            Assert.True(ring.TryPush(i));
            Assert.True(ring.TryPop(out byte v));
            Assert.Equal(i, v);
        }
    }

    [Fact]
    public void Rejects_a_zero_capacity_before_calling_native_code()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new NativeRing(0).Dispose());
    }

    [Fact]
    public void A_second_Dispose_does_nothing()
    {
        var ring = new NativeRing(2);
        ring.Dispose();
        ring.Dispose();
    }

    [Fact]
    public void Using_the_ring_after_Dispose_throws_instead_of_touching_freed_memory()
    {
        var ring = new NativeRing(2);
        ring.Dispose();
        Assert.Throws<ObjectDisposedException>(() => ring.TryPush(1));
    }
}
