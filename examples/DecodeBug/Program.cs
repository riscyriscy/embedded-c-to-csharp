using Bench.Protocol;

// The decoder as first written: it never checks that the output fits in dst.
static bool LegacyTryDecode(ReadOnlySpan<byte> src, Span<byte> dst, out int written)
{
    written = 0;
    int read = 0;
    while (read < src.Length)
    {
        byte code = src[read++];
        if (code == 0 || read + code - 1 > src.Length)
        {
            return false;
        }
        for (int i = 1; i < code; i++)
        {
            dst[written++] = src[read++];
        }
        if (code < 0xFF && read < src.Length)
        {
            dst[written++] = 0;
        }
    }
    return true;
}

int maxPending = Cobs.MaxEncodedLength(Frame.MaxRawSize);      // what FrameReader accepts before a delimiter
Console.WriteLine($"FrameReader pending limit: {maxPending} bytes, decode buffer: {Frame.MaxRawSize} bytes");

// One random trial: noise with no zero bytes, up to the pending limit
static byte[] Noise(Random rng, int max)
{
    var data = new byte[rng.Next(1, max + 1)];
    for (int i = 0; i < data.Length; i++)
    {
        data[i] = (byte)rng.Next(1, 256);
    }
    return data;
}

int Fuzz(string name, Func<byte[], byte[], bool> decode, int seed)
{
    var rng = new Random(seed);
    for (int i = 0; i < 200_000; i++)
    {
        byte[] noise = Noise(rng, maxPending);
        var dst = new byte[Frame.MaxRawSize];
        try
        {
            decode(noise, dst);
        }
        catch (Exception e)
        {
            Console.WriteLine($"{name}: seed {seed}, trial {i}: {e.GetType().Name} on {noise.Length} input bytes");
            return 1;
        }
    }
    Console.WriteLine($"{name}: seed {seed}, 200000 trials, no exception");
    return 0;
}

_ = Fuzz("legacy", (s, d) => LegacyTryDecode(s, d, out _), seed: 1);
_ = Fuzz("fixed ", (s, d) => Cobs.TryDecode(s, d, out _), seed: 1);

// The deterministic worst case: every byte a code of 0x02 (one data byte, then an implied zero)
byte[] worst = Enumerable.Repeat((byte)0x02, maxPending).ToArray();
var big = new byte[1024];
Cobs.TryDecode(worst, big, out int needed);
try
{
    LegacyTryDecode(worst, new byte[Frame.MaxRawSize], out _);
}
catch (IndexOutOfRangeException)
{
    Console.WriteLine($"worst case: {maxPending} bytes of 0x02 decode to {needed} bytes, destination holds {Frame.MaxRawSize}: IndexOutOfRangeException");
}
bool ok = Cobs.TryDecode(worst, new byte[Frame.MaxRawSize], out int written);
Console.WriteLine($"fixed decoder on the worst case: returned {ok}, wrote {written}");
return 0;
