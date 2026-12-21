using System.Globalization;
using System.Text;
using Fidus.Protocol.Native;
using Fidus.TestKit;

namespace Fidus.Protocol.Tests;

/// <summary>A hand-written fake of the board: feed it bytes, read back what the firmware wrote.</summary>
internal sealed class FakeBoard : IBoard
{
    private readonly Queue<byte> _rx = new();
    private readonly List<byte> _tx = [];

    public uint Now { get; set; }
    public short Temp { get; set; }

    public void Send(string text) { foreach (byte b in Encoding.ASCII.GetBytes(text)) { _rx.Enqueue(b); } }
    public string Sent => Encoding.ASCII.GetString(_tx.ToArray());

    public bool TryReadByte(out byte value) => _rx.TryDequeue(out value);
    public void Write(ReadOnlySpan<byte> data) => _tx.AddRange(data.ToArray());
    public uint Millis() => Now;
    public short TemperatureCentidegrees() => Temp;
}

public class FirmwareTests
{
    [Fact]
    public void Ping_gets_pong()
    {
        var board = new FakeBoard();
        using var parser = new CmdParser(board);
        board.Send("PING\r\n");
        parser.Poll();
        Assert.Equal("PONG\r\n", board.Sent);
    }

    [Fact]
    public void Runs_every_transcript_in_the_shared_vector_file()
    {
        var failures = new List<string>();
        string? name = null;
        FakeBoard? board = null;
        foreach (string line in File.ReadLines(Path.Combine(Vectors.Dir, "cmdparser.txt")))
        {
            if (line.StartsWith("case ", StringComparison.Ordinal)) { name = line[5..]; board = new FakeBoard(); }
            else if (line.StartsWith("temp ", StringComparison.Ordinal)) { board!.Temp = short.Parse(line[5..], CultureInfo.InvariantCulture); }
            else if (line.StartsWith("millis ", StringComparison.Ordinal)) { board!.Now = uint.Parse(line[7..], CultureInfo.InvariantCulture); }
            else if (line.StartsWith("send ", StringComparison.Ordinal)) { board!.Send(Unescape(line[5..])); }
            else if (line.StartsWith("expect ", StringComparison.Ordinal))
            {
                using var parser = new CmdParser(board!);
                parser.Poll();
                if (board!.Sent != Unescape(line[7..]))
                {
                    failures.Add($"{name}: got \"{board.Sent.ReplaceLineEndings("\\n")}\"");
                }
            }
        }
        Assert.Empty(failures);
    }

    [Fact]
    public void Rate_is_readable_through_the_C_accessor()
    {
        var board = new FakeBoard();
        using var parser = new CmdParser(board);
        Assert.Equal((ushort)10, parser.RateHz);
        board.Send("RATE 250\n");
        parser.Poll();
        Assert.Equal((ushort)250, parser.RateHz);
    }

    [Fact]
    public void Exception_in_a_board_callback_surfaces_from_Poll_and_not_inside_C()
    {
        var board = new ThrowingBoard();
        using var parser = new CmdParser(board);
        var e = Assert.Throws<InvalidOperationException>(parser.Poll);
        Assert.Equal("ADC offline", e.Message);
    }

    [Fact]
    public void Two_parsers_do_not_share_state()
    {
        var a = new FakeBoard();
        var b = new FakeBoard();
        using var pa = new CmdParser(a);
        using var pb = new CmdParser(b);
        a.Send("RATE 99\n");
        pa.Poll();
        pb.Poll();
        Assert.Equal((ushort)99, pa.RateHz);
        Assert.Equal((ushort)10, pb.RateHz);
    }

    [Fact]
    public void Poll_reads_until_the_uart_is_empty_and_then_stops()
    {
        var board = new CountingBoard();
        board.Send("PING\n");
        using var parser = new CmdParser(board);
        parser.Poll();
        Assert.Equal(6, board.Reads);                          // five bytes, then one read that found nothing
        Assert.Equal(1, board.Writes.Count(w => w == "PONG"));
    }

    /// <summary>A spy: a fake that also records how it was called.</summary>
    private sealed class CountingBoard : IBoard
    {
        private readonly Queue<byte> _rx = new();
        public int Reads { get; private set; }
        public List<string> Writes { get; } = [];

        public void Send(string text) { foreach (byte b in Encoding.ASCII.GetBytes(text)) { _rx.Enqueue(b); } }
        public bool TryReadByte(out byte value) { Reads++; return _rx.TryDequeue(out value); }
        public void Write(ReadOnlySpan<byte> data) => Writes.Add(Encoding.ASCII.GetString(data).TrimEnd('\r', '\n'));
        public uint Millis() => 0;
        public short TemperatureCentidegrees() => 0;
    }

    private sealed class ThrowingBoard : IBoard
    {
        public bool TryReadByte(out byte value) => throw new InvalidOperationException("ADC offline");
        public void Write(ReadOnlySpan<byte> data) { }
        public uint Millis() => 0;
        public short TemperatureCentidegrees() => 0;
    }

    private static string Unescape(string s) => s.Replace("\\r", "\r").Replace("\\n", "\n");
}
