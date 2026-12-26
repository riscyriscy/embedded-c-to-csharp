using Bench.TestKit;

namespace Bench.Protocol.Tests;

/// <summary>Property tests, written by hand: random inputs from a seeded generator, one rule that must hold
/// for every input. The seed is printed on failure, so a failing case can be replayed.</summary>
public class PropertyTests
{
    private const int Iterations = 20_000;

    /// <summary>Random bytes, biased toward zeros and 0xFF: the values COBS treats specially.</summary>
    private static byte[] RandomBytes(Random rng, int maxLength)
    {
        var data = new byte[rng.Next(0, maxLength + 1)];
        for (int i = 0; i < data.Length; i++)
        {
            data[i] = rng.Next(4) switch { 0 => (byte)0, 1 => (byte)0xFF, _ => (byte)rng.Next(256) };
        }
        return data;
    }

    [Fact]
    public void Decode_of_encode_is_the_original()
    {
        const int seed = 1;
        var rng = new Random(seed);
        for (int i = 0; i < Iterations; i++)
        {
            byte[] raw = RandomBytes(rng, Frame.MaxRawSize);
            var enc = new byte[Cobs.MaxEncodedLength(raw.Length)];
            int n = Cobs.Encode(raw, enc);
            var dec = new byte[raw.Length];
            Assert.True(Cobs.TryDecode(enc.AsSpan(0, n), dec, out int m), $"seed {seed}, iteration {i}: decode failed");
            Assert.Equal(raw, dec.AsSpan(0, m));
        }
    }

    [Fact]
    public void Encoded_output_never_contains_the_delimiter_and_never_exceeds_the_bound()
    {
        var rng = new Random(2);
        for (int i = 0; i < Iterations; i++)
        {
            byte[] raw = RandomBytes(rng, Frame.MaxRawSize);
            var enc = new byte[Cobs.MaxEncodedLength(raw.Length)];
            int n = Cobs.Encode(raw, enc);
            Assert.True(n <= enc.Length);
            Assert.False(enc.AsSpan(0, n).Contains((byte)0), $"iteration {i}: zero in output");
        }
    }

    [Fact]
    public void Decoding_arbitrary_bytes_never_throws_and_never_writes_past_the_destination()
    {
        // The input is whatever a noisy line delivered, up to the largest "pending" size FrameReader accepts.
        var rng = new Random(3);
        int maxPending = Cobs.MaxEncodedLength(Frame.MaxRawSize);
        for (int i = 0; i < Iterations; i++)
        {
            byte[] noise = RandomBytes(rng, maxPending).Where(b => b != 0).ToArray();
            var dst = new byte[Frame.MaxRawSize];
            Cobs.TryDecode(noise, dst, out int written);          // must return, not throw
            Assert.True(written <= dst.Length, $"iteration {i}: wrote {written} into {dst.Length}");
        }
    }

    [Fact]
    public void Decoding_the_worst_case_input_does_not_overrun()
    {
        // The input that exposed the original bug: 264 non-zero bytes, every one a code byte of 0x02.
        byte[] worst = Enumerable.Repeat((byte)0x02, Cobs.MaxEncodedLength(Frame.MaxRawSize)).ToArray();
        Cobs.TryDecode(worst, new byte[Frame.MaxRawSize], out int written);
        Assert.True(written <= Frame.MaxRawSize);
    }

    [Fact]
    public void Any_single_bit_flip_in_a_frame_is_detected()
    {
        var rng = new Random(4);
        for (int i = 0; i < 2000; i++)
        {
            var payload = new byte[rng.Next(0, 40)];
            rng.NextBytes(payload);
            var buf = new byte[Frame.MaxRawSize];
            int n = new Frame(MessageType.Telemetry, (byte)i, payload).WriteTo(buf);
            int bit = rng.Next(n * 8);
            buf[bit / 8] ^= (byte)(1 << (bit % 8));
            Assert.True(Frame.TryParse(buf.AsSpan(0, n), out _) != FrameError.None, $"iteration {i}, bit {bit} not detected");
        }
    }
}
