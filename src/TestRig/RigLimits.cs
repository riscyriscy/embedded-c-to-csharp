namespace TestRig;

/// <summary>The pass band for one run, like the limits table of a production test specification.</summary>
internal sealed record RigLimits(
    double MinTempC,
    double MaxTempC,
    double MinSupplyV,
    double MaxSupplyV,
    int MinSamples,
    double MaxBadFrameRatio)
{
    public static RigLimits Default { get; } = new(15.0, 40.0, 3.0, 3.6, 10, 0.20);
}
