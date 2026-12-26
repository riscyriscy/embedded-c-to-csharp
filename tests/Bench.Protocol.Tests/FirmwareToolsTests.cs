using Bench.FirmwareTools;
using Bench.Protocol;
using Bench.TestKit;

namespace Bench.Protocol.Tests;

public class FirmwareToolsTests
{
    private static string SampleHex => File.ReadAllText(Path.Combine(Vectors.Dir, "sample.hex"));

    [Fact]
    public void Intel_hex_sample_has_two_segments_a_start_address_and_the_expected_crc()
    {
        Assert.True(IntelHex.TryParse(SampleHex, out HexImage? image, out string error), error);
        Assert.Equal(2, image!.Segments.Count);
        Assert.Equal(0x08000000u, image.Segments[0].Address);
        Assert.Equal(64, image.Segments[0].Data.Length);
        Assert.Equal(0x08000100u, image.Segments[1].Address);
        Assert.Equal(0x08000041u, image.StartAddress!.Value);
        byte[] flat = image.Flatten();
        Assert.Equal(288, flat.Length);
        // The expected value was computed by an independent bitwise implementation in the generator script.
        Assert.Equal((ushort)0xFCBE, Crc16.Compute(flat));
    }

    [Fact]
    public void Intel_hex_rejects_a_bad_checksum_and_names_the_line()
    {
        string damaged = SampleHex.Replace(":10000000030A", ":10000000040A", StringComparison.Ordinal);
        Assert.False(IntelHex.TryParse(damaged, out _, out string error));
        Assert.True(error.StartsWith("line 2", StringComparison.Ordinal) && error.Contains("checksum", StringComparison.Ordinal), error);
    }

    [Fact]
    public void Intel_hex_rejects_a_file_with_no_end_record_and_overlapping_records()
    {
        string noEnd = SampleHex.Replace(":00000001FF", string.Empty, StringComparison.Ordinal);
        Assert.False(IntelHex.TryParse(noEnd, out _, out string error));
        Assert.Equal("no end-of-file record", error);

        string overlap = IntelHex.DataRecord(0x0000, new byte[16]) + "\n" + IntelHex.DataRecord(0x0008, new byte[16]) + "\n:00000001FF\n";
        Assert.False(IntelHex.TryParse(overlap, out _, out error));
        Assert.True(error.StartsWith("records overlap", StringComparison.Ordinal), error);
    }

    [Fact]
    public void Intel_hex_writer_and_parser_agree_and_touching_records_merge()
    {
        byte[] first = [1, 2, 3, 4];
        byte[] second = [5, 6];
        string text = IntelHex.DataRecord(0x0010, first) + "\n" + IntelHex.DataRecord(0x0014, second) + "\n:00000001FF\n";
        Assert.True(IntelHex.TryParse(text, out HexImage? image, out string error), error);
        Assert.Equal(1, image!.Segments.Count);
        Assert.Equal(new byte[] { 1, 2, 3, 4, 5, 6 }, image.Segments[0].Data.ToArray());
    }

    [Fact]
    public void Modbus_crc_matches_the_check_value_and_a_widely_quoted_read_request()
    {
        // 0x4B37 is the catalogued check value of CRC-16/MODBUS for the text 123456789, so the algorithm is the right one.
        Assert.Equal((ushort)0x4B37, ModbusRtu.Crc("123456789"u8));
        // 01 03 00 00 00 0A is a read request that many Modbus guides use, and its CRC is C5 CD on the wire.
        Assert.Equal((ushort)0xCDC5, ModbusRtu.Crc([0x01, 0x03, 0x00, 0x00, 0x00, 0x0A]));
        byte[] frame = ModbusRtu.ReadHoldingRegisters(1, 0, 10);
        Assert.Equal(new byte[] { 0x01, 0x03, 0x00, 0x00, 0x00, 0x0A, 0xC5, 0xCD }, frame);
        Assert.True(ModbusRtu.HasValidCrc(frame));
    }

    [Fact]
    public void Modbus_response_registers_are_read_big_endian_and_a_flipped_bit_is_refused()
    {
        byte[] body = [0x01, 0x03, 0x04, 0x00, 0x06, 0x01, 0x2C];
        ushort crc = ModbusRtu.Crc(body);
        byte[] response = [.. body, (byte)crc, (byte)(crc >> 8)];
        Assert.True(ModbusRtu.TryReadRegisters(response, out ushort[] values));
        Assert.True(values.SequenceEqual(new ushort[] { 6, 300 }), "register values");

        response[4] ^= 0x01;
        Assert.False(ModbusRtu.TryReadRegisters(response, out _));
    }

    [Fact]
    public void Can_frame_flags_and_data_length_are_decoded()
    {
        byte[] standard = SocketCan.Build(0x123, extended: false, [0xDE, 0xAD]);
        Assert.True(SocketCan.TryParse(standard, out CanFrame f));
        Assert.Equal(0x123u, f.Id);
        Assert.False(f.Extended);
        Assert.Equal(new byte[] { 0xDE, 0xAD }, f.Data);

        byte[] extended = SocketCan.Build(0x18DAF110, extended: true, [1, 2, 3, 4, 5, 6, 7, 8]);
        Assert.True(SocketCan.TryParse(extended, out f));
        Assert.True(f.Extended);
        Assert.Equal(0x18DAF110u, f.Id);

        extended[4] = 9;   // a length above eight is not a CAN frame
        Assert.False(SocketCan.TryParse(extended, out _));
        Assert.False(SocketCan.TryParse(extended.AsSpan(0, 12), out _));
    }

    [Fact]
    public void Size_output_is_parsed_and_budgets_name_what_is_over()
    {
        // The two lines that `size native/libcrc16.so` printed on the machine of this book (captures/size.txt).
        string output = "   text\t   data\t    bss\t    dec\t    hex\tfilename\n   1015\t    432\t      8\t   1455\t    5af\tnative/libcrc16.so\n";
        Assert.True(SizeReport.TryParse(output, out SizeReport? r));
        Assert.Equal(1447L, r!.Flash);
        Assert.Equal(440L, r.Ram);
        Assert.Equal("native/libcrc16.so", r.File);
        Assert.Empty(r.Over(flashBudget: 2000, ramBudget: 512).ToArray());
        string[] problems = r.Over(flashBudget: 1400, ramBudget: 400).ToArray();
        Assert.Equal(2, problems.Length);
        Assert.True(problems[0].Contains("exceeds the budget of 1400 by 47", StringComparison.Ordinal), problems[0]);
        Assert.False(SizeReport.TryParse("no size output here", out _));
    }
}
