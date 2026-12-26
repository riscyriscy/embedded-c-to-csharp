namespace Bench.Protocol.Tests;

/// <summary>Finds and parses the vector files that the C tests read as well.</summary>
internal static class Vectors
{
    public static string Dir
    {
        get
        {
            string? env = Environment.GetEnvironmentVariable("BENCH_VECTORS");
            if (!string.IsNullOrEmpty(env))
            {
                return env;
            }
            // Walk up from the test binary until a "vectors" folder appears
            for (var d = new DirectoryInfo(AppContext.BaseDirectory); d is not null; d = d.Parent)
            {
                string candidate = Path.Combine(d.FullName, "vectors");
                if (Directory.Exists(candidate))
                {
                    return candidate;
                }
            }
            throw new DirectoryNotFoundException("vectors folder not found; set BENCH_VECTORS");
        }
    }

    public static byte[] FromHex(string hex) => hex == "-" ? [] : Convert.FromHexString(hex);

    /// <summary>Lines of "name field field", skipping comments and blanks.</summary>
    public static IEnumerable<string[]> Rows(string file) =>
        File.ReadLines(Path.Combine(Dir, file))
            .Where(l => l.Length > 0 && l[0] != '#')
            .Select(l => l.Split(' ', StringSplitOptions.RemoveEmptyEntries));
}
