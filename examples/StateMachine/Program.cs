// Runs vectors/linkstate.txt against Link.Step: the same file test_link_state.c reads.
string file = args.Length > 0 ? args[0] : "vectors/linkstate.txt";
int cases = 0, failures = 0;

foreach (string line in File.ReadLines(file))
{
    if (line.StartsWith('#') || string.IsNullOrWhiteSpace(line))
    {
        continue;
    }
    cases++;
    string[] fields = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    if (fields is not [var name, var events, var want])
    {
        Console.WriteLine($"FAIL malformed line: {line}");
        failures++;
        continue;
    }

    Link link = default;
    foreach (char c in events)
    {
        link = link.Step(Decode(c));
    }
    if (link.State != Enum.Parse<LinkState>(want, ignoreCase: true))
    {
        Console.WriteLine($"FAIL {name} (got {link.State}, want {want})");
        failures++;
    }
}

Console.WriteLine($"{cases} cases, {failures} failed");
return failures != 0 || cases == 0 ? 1 : 0;

static LinkEvent Decode(char c) => c switch
{
    'S' => LinkEvent.Start,
    'X' => LinkEvent.Stop,
    'G' => LinkEvent.Good,
    'B' => LinkEvent.Bad,
    'T' => LinkEvent.Silence,
    _ => throw new FormatException($"unknown event '{c}'"),
};
