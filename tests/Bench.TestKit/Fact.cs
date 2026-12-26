namespace Bench.TestKit;

/// <summary>Marks a public instance method as a test. Same name and meaning as xUnit's [Fact].</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class FactAttribute : Attribute
{
}

public sealed class AssertException(string message) : Exception(message)
{
}
