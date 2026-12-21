namespace Fidus.Protocol;

/// <summary>C# 14 extension members: adds a method to a type you don't own.</summary>
public static class HexExtensions
{
    extension(ReadOnlySpan<byte> bytes)
    {
        public string ToHex() => Convert.ToHexString(bytes);
    }
}
