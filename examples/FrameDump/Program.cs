using Fidus.Protocol;

// One telemetry sample, taken step by step from engineering units to the bytes on the wire
var sample = new Telemetry(TimeSpan.FromMilliseconds(1000), 25.87, 3.300, TelemetryStatus.OverTemp);

var payload = new byte[Telemetry.WireSize];
sample.WriteTo(payload);
Console.WriteLine($"payload   {payload.AsSpan().ToHex()}   (9 bytes: uptime u32, temp i16, supply u16, status u8)");

var raw = new byte[Frame.MaxRawSize];
int rawLen = new Frame(MessageType.Telemetry, 5, payload).WriteTo(raw);
Console.WriteLine($"frame     {raw.AsSpan(0, rawLen).ToHex()}   ({rawLen} bytes: type 10, seq 05, len 0009, payload, crc)");
Console.WriteLine($"crc16     {Crc16.Compute(raw.AsSpan(0, rawLen - 2)):X4} over the first {rawLen - 2} bytes, sent little endian");

var enc = new byte[Cobs.MaxEncodedLength(rawLen) + 1];
int encLen = Cobs.Encode(raw.AsSpan(0, rawLen), enc);
enc[encLen++] = 0x00;
Console.WriteLine($"on wire   {enc.AsSpan(0, encLen).ToHex()}   ({encLen} bytes, the last is the 00 delimiter)");

// And back
Cobs.TryDecode(enc.AsSpan(0, encLen - 1), raw, out int decLen);
Frame.TryParse(raw.AsSpan(0, decLen), out Frame frame);
Console.WriteLine($"decoded   {frame.Type} seq {frame.Sequence}, {Telemetry.Parse(frame.Payload.Span)}");
Console.WriteLine($"overlay   {Telemetry.ParseOverlay(frame.Payload.Span) == Telemetry.Parse(frame.Payload.Span)} (struct overlay and field-by-field decode agree)");
