var port = new PortConfig("/dev/ttyUSB0") { Baud = 115200 };
var fast = port with { Baud = 921600 };                 // a copy with one property changed

Console.WriteLine(port);
Console.WriteLine(fast);
Console.WriteLine($"port == fast: {port == fast}");
Console.WriteLine($"port == fast with the old rate: {port == fast with { Baud = 115200 }}");

internal sealed record PortConfig(string Path)          // Path comes from the parameter list
{
    public int Baud { get; init; } = 9600;              // set only while the object is built
    public int BytesPerSecond => Baud / 10;             // computed: 10 wire bits per byte
}
