using Bench.Protocol.Native;
using Bench.TestKit;

namespace Bench.Protocol.Tests;

public class CrcTests
{
    [Fact]
    public void Check_string_gives_the_published_check_value()
    {
        Assert.Equal(Crc16.CheckValue, Crc16.Compute("123456789"u8));
    }

    [Fact]
    public void Matches_every_vector_in_the_shared_file()
    {
        var failures = new List<string>();
        foreach (string[] row in Vectors.Rows("crc16.txt"))
        {
            ushort want = Convert.ToUInt16(row[2], 16);
            ushort got = Crc16.Compute(Vectors.FromHex(row[1]));
            if (got != want)
            {
                failures.Add($"{row[0]}: want {want:X4}, got {got:X4}");
            }
        }
        Assert.Empty(failures);
    }

    [Fact]
    public void Managed_and_native_implementations_agree_on_random_data()
    {
        var rng = new Random(12345);                       // fixed seed: a failure reproduces
        for (int i = 0; i < 2000; i++)
        {
            var data = new byte[rng.Next(0, 300)];
            rng.NextBytes(data);
            Assert.Equal(NativeCrc.Compute(data), Crc16.Compute(data));
        }
    }
}
