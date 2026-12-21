using System.Collections;

namespace Fidus.TestKit;

public static class Assert
{
    public static void True(bool condition, string? message = null)
    {
        if (!condition)
        {
            throw new AssertException(message ?? "Assert.True failed");
        }
    }

    public static void False(bool condition, string? message = null) => True(!condition, message ?? "Assert.False failed");

    public static void Equal<T>(T expected, T actual)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
        {
            throw new AssertException($"expected: {expected}\n  actual: {actual}");
        }
    }

    public static void Equal(double expected, double actual, double tolerance)
    {
        if (Math.Abs(expected - actual) > tolerance)
        {
            throw new AssertException($"expected: {expected} +/- {tolerance}\n  actual: {actual}");
        }
    }

    /// <summary>Without this overload, Equal(byte[], byte[]) binds to Equal&lt;T&gt; and compares references.</summary>
    public static void Equal(byte[] expected, byte[] actual) => Equal(expected.AsSpan(), actual.AsSpan());

    public static void Equal(ReadOnlySpan<byte> expected, ReadOnlySpan<byte> actual)
    {
        if (!expected.SequenceEqual(actual))
        {
            throw new AssertException($"expected: {Convert.ToHexString(expected)}\n  actual: {Convert.ToHexString(actual)}");
        }
    }

    public static void Empty(IEnumerable collection)
    {
        var items = collection.Cast<object?>().ToList();
        if (items.Count != 0)
        {
            throw new AssertException($"expected empty, got {items.Count} item(s), first: {items[0]}");
        }
    }

    public static T Throws<T>(Action action) where T : Exception
    {
        try
        {
            action();
        }
        catch (T expected)
        {
            return expected;
        }
        catch (Exception other)
        {
            throw new AssertException($"expected {typeof(T).Name}, got {other.GetType().Name}: {other.Message}");
        }
        throw new AssertException($"expected {typeof(T).Name}, nothing was thrown");
    }

    public static async Task<T> ThrowsAsync<T>(Task task) where T : Exception
    {
        try
        {
            await task;
        }
        catch (T expected)
        {
            return expected;
        }
        catch (Exception other)
        {
            throw new AssertException($"expected {typeof(T).Name}, got {other.GetType().Name}: {other.Message}");
        }
        throw new AssertException($"expected {typeof(T).Name}, nothing was thrown");
    }

    public static void Fail(string message) => throw new AssertException(message);
}
