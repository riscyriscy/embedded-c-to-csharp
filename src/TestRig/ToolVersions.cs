using System.ComponentModel;
using System.Diagnostics;

namespace TestRig;

/// <summary>Runs another program and captures what it prints, as a Makefile or a script would.</summary>
internal static class ToolVersions
{
    /// <summary>First line of standard output, or a short note when the tool is missing or fails.</summary>
    public static async Task<string> FirstLineAsync(
        string file, string[] args, TimeSpan timeout, CancellationToken ct)
    {
        var info = new ProcessStartInfo(file)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        foreach (string a in args)
        {
            info.ArgumentList.Add(a);          // one argument per entry: no shell, no quoting
        }

        try
        {
            using Process p = Process.Start(info)
                ?? throw new InvalidOperationException("process did not start");
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
            limit.CancelAfter(timeout);
            Task<string> output = p.StandardOutput.ReadToEndAsync(limit.Token);
            Task<string> errors = p.StandardError.ReadToEndAsync(limit.Token);
            try
            {
                await p.WaitForExitAsync(limit.Token);
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                p.Kill(entireProcessTree: true);
                return $"timed out after {timeout.TotalSeconds:F0} s";
            }
            string text = await output;
            await errors;
            string first = text.Split('\n', 2)[0].Trim();
            return p.ExitCode == 0 && first.Length > 0 ? first : $"exit code {p.ExitCode}";
        }
        catch (Win32Exception)
        {
            return "not found";
        }
    }

    public static async Task<IReadOnlyDictionary<string, string>> CollectAsync(CancellationToken ct)
    {
        var timeout = TimeSpan.FromSeconds(10);
        var tools = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["dotnet"] = await FirstLineAsync("dotnet", ["--version"], timeout, ct),
            ["gcc"] = await FirstLineAsync("gcc", ["--version"], timeout, ct),
            ["cmake"] = await FirstLineAsync("cmake", ["--version"], timeout, ct),
        };
        return tools;
    }
}
