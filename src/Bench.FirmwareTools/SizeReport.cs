using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace Bench.FirmwareTools;

/// <summary>The three section totals that the GNU size command prints by default.</summary>
public sealed record SizeReport(long Text, long Data, long Bss, string File)
{
    /// <summary>Code, constants and the initial values of data occupy flash.</summary>
    public long Flash => Text + Data;

    /// <summary>Initialized and zero-initialized data occupy RAM at run time.</summary>
    public long Ram => Data + Bss;

    /// <summary>Reads the line under the header: text, data, bss, dec, hex, name.</summary>
    public static bool TryParse(string output, [NotNullWhen(true)] out SizeReport? report)
    {
        report = null;
        const StringSplitOptions Trim =
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries;
        string[] lines = output.Split('\n', Trim);
        if (lines.Length < 2 || !lines[0].StartsWith("text", StringComparison.Ordinal))
        {
            return false;
        }
        string[] f = lines[1].Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        NumberStyles n = NumberStyles.None;
        CultureInfo c = CultureInfo.InvariantCulture;
        if (f.Length < 6
            || !long.TryParse(f[0], n, c, out long text)
            || !long.TryParse(f[1], n, c, out long data)
            || !long.TryParse(f[2], n, c, out long bss))
        {
            return false;
        }
        report = new SizeReport(text, data, bss, f[5]);
        return true;
    }

    /// <summary>Names each budget that is over, so a failing log says what to cut.</summary>
    public IReadOnlyList<string> Over(long flashBudget, long ramBudget)
    {
        var problems = new List<string>();
        if (Flash > flashBudget)
        {
            problems.Add($"flash {Flash} bytes exceeds the budget of {flashBudget} "
                + $"by {Flash - flashBudget}");
        }
        if (Ram > ramBudget)
        {
            problems.Add($"RAM {Ram} bytes exceeds the budget of {ramBudget} "
                + $"by {Ram - ramBudget}");
        }
        return problems;
    }
}
