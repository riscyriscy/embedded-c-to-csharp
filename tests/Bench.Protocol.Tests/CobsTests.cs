using Bench.TestKit;

namespace Bench.Protocol.Tests;

public class CobsTests
{
    [Fact]
    public void Encodes_every_vector_in_the_shared_file()
    {
        var failures = new List<string>();
        foreach (string[] row in Vectors.Rows("cobs.txt"))
        {
            byte[] raw = Vectors.FromHex(row[1]);
            byte[] want = Vectors.FromHex(row[2]);
            var dst = new byte[Cobs.MaxEncodedLength(raw.Length)];
            int n = Cobs.Encode(raw, dst);
            if (!dst.AsSpan(0, n).SequenceEqual(want))
            {
                failures.Add($"{row[0]}: want {row[2][..Math.Min(20, row[2].Length)]}, got {Convert.ToHexString(dst.AsSpan(0, Math.Min(n, 10)))}");
            }
        }
        Assert.Empty(failures);
    }

    [Fact]
    public void Decodes_every_vector_in_the_shared_file()
    {
        var failures = new List<string>();
        foreach (string[] row in Vectors.Rows("cobs.txt"))
        {
            byte[] want = Vectors.FromHex(row[1]);
            var dst = new byte[want.Length];
            bool ok = Cobs.TryDecode(Vectors.FromHex(row[2]), dst, out int n);
            if (!ok || !dst.AsSpan(0, n).SequenceEqual(want))
            {
                failures.Add(row[0]);
            }
        }
        Assert.Empty(failures);
    }

    [Fact]
    public void Rejects_a_zero_code_byte()
    {
        Assert.False(Cobs.TryDecode([0x00, 0x01], new byte[8], out _));
    }

    [Fact]
    public void Rejects_a_block_that_runs_past_the_end()
    {
        Assert.False(Cobs.TryDecode([0x05, 0x11, 0x22], new byte[8], out _));
    }

    [Fact]
    public void Rejects_output_that_does_not_fit_instead_of_overrunning()
    {
        // 264 bytes of 0x02 decode to 263 bytes; the destination holds 262
        byte[] encoded = Enumerable.Repeat((byte)0x02, 264).ToArray();
        Assert.False(Cobs.TryDecode(encoded, new byte[Frame.MaxRawSize], out _));
    }
}
