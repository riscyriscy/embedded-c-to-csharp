using Bench.FirmwareTools;
using Bench.Protocol;

if (args.Length != 1)
{
    Console.Error.WriteLine("usage: HexTool <file.hex>");
    return 2;
}

if (!IntelHex.TryParse(File.ReadAllText(args[0]), out HexImage? image, out string error))
{
    Console.Error.WriteLine($"{args[0]}: {error}");
    return 1;
}

Console.WriteLine($"segments: {image.Segments.Count}");
foreach (HexSegment s in image.Segments)
{
    Console.WriteLine($"  0x{s.Address:X8} to 0x{s.EndAddress:X8}  {s.Data.Length,5} bytes");
}
byte[] flat = image.Flatten();
Console.WriteLine($"start address: {(image.StartAddress is uint a ? $"0x{a:X8}" : "none")}");
Console.WriteLine($"data bytes {image.TotalBytes}, image size with gaps {flat.Length}");
Console.WriteLine($"CRC-16 of the flattened image (gaps 0xFF): {Crc16.Compute(flat):X4}");
return 0;
