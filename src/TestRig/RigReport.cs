using System.Text.Json.Serialization;

namespace TestRig;

/// <summary>What one run writes to disk. Plain data, so it serializes without reflection.</summary>
internal sealed record RigReport(
    string Verdict,
    string StartedUtc,
    double RequestedSeconds,
    int Samples,
    double TempMinC,
    double TempMaxC,
    double TempMeanC,
    double SupplyMinV,
    double SupplyMaxV,
    long GoodFrames,
    long BadCrcFrames,
    long MalformedFrames,
    IReadOnlyList<string> Failures,
    IReadOnlyDictionary<string, string> Tools);

/// <summary>Source-generated serialization: the JSON code is written at build time, so the report works under
/// Native AOT and costs nothing at start-up.</summary>
[JsonSourceGenerationOptions(WriteIndented = true, PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(RigReport))]
internal sealed partial class RigJson : JsonSerializerContext;
