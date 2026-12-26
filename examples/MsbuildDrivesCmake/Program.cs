using Bench.Protocol.Native;

ReadOnlySpan<byte> check = "123456789"u8;
Console.WriteLine($"native crc16 of \"123456789\" = {NativeCrc.Compute(check):X4}");
