using Bench.Protocol;

Console.WriteLine($"managed crc16 of \"123456789\" = {Crc16.Compute("123456789"u8):X4}, restored from a package");
