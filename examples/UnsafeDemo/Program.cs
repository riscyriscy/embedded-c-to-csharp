using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

// A packed layout, as a C programmer would write it with #pragma pack(1).
// The bytes on the wire are little-endian, and this machine is little-endian too.
// seq 42, temperature 2499 (24.99 C), supply 3000 mV, flags 1
byte[] wire = [0x2A, 0x00, 0xC3, 0x09, 0xB8, 0x0B, 0x01];

Console.WriteLine($"Unsafe.SizeOf<Sample>() = {Unsafe.SizeOf<Sample>()}");

// 1. The C way: pin the array, cast the pointer, read through it.
unsafe
{
    fixed (byte* p = wire)                 // 'fixed' stops the collector moving the array
    {
        Sample* s = (Sample*)p;                 // like (struct sample *)buf
        Console.WriteLine($"pointer cast : seq {s->Seq}, temp {s->TempCentiC}, "
            + $"supply {s->SupplyMv}, flags {s->Flags}");
        byte* q = p + 2;                        // arithmetic on a byte* counts in bytes
        Console.WriteLine($"pointer step : byte at +2 is 0x{*q:X2}, distance {q - p}");
    }
}

// 2. The safe way: the same fields through spans, with bounds checks and explicit byte order.
ReadOnlySpan<byte> span = wire;
var safe = new Sample
{
    Seq = BinaryPrimitives.ReadUInt16LittleEndian(span),
    TempCentiC = BinaryPrimitives.ReadInt16LittleEndian(span[2..]),
    SupplyMv = BinaryPrimitives.ReadUInt16LittleEndian(span[4..]),
    Flags = span[6],
};
Console.WriteLine($"BinaryPrimitives: seq {safe.Seq}, temp {safe.TempCentiC}, "
    + $"supply {safe.SupplyMv}, flags {safe.Flags}");

// 3. MemoryMarshal.Read gives the overlay without the pointer, and still checks the length.
Sample overlay = MemoryMarshal.Read<Sample>(span);
Console.WriteLine($"MemoryMarshal    : seq {overlay.Seq}, "
    + $"equal to the BinaryPrimitives result: {overlay.Equals(safe)}");
try
{
    _ = MemoryMarshal.Read<Sample>(span[..4]);
}
catch (ArgumentOutOfRangeException)
{
    Console.WriteLine("MemoryMarshal    : a 4-byte span is refused; "
        + "a pointer cast would have read past it");
}

// 4. A fixed-size buffer inside a struct, like char name[8] in a C struct.
unsafe
{
    var tag = new Tag();
    for (int i = 0; i < 4; i++)
    {
        tag.Name[i] = (byte)('A' + i);
    }
    string name = System.Text.Encoding.ASCII.GetString(tag.Name, 4);
    Console.WriteLine($"fixed buffer     : sizeof(Tag) = {sizeof(Tag)}, name = {name}");
}

// 5. stackalloc, as in alloca() or a local array, and a pointer to it.
unsafe
{
    byte* local = stackalloc byte[16];
    for (int i = 0; i < 16; i++)
    {
        local[i] = (byte)(i * i);
    }
    Console.WriteLine($"stackalloc       : local[15] = {local[15]}");
}

// 6. A function pointer, the closest thing to a C function pointer type.
unsafe
{
    delegate*<int, int> op = &Square;
    Console.WriteLine($"function pointer : op(12) = {op(12)}");
}

static int Square(int x) => x * x;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal struct Sample
{
    public ushort Seq;
    public short TempCentiC;
    public ushort SupplyMv;
    public byte Flags;
}

internal unsafe struct Tag
{
    public fixed byte Name[8];
}
