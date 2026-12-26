using Bench.TestKit;

namespace Bench.Protocol.Tests;

public class TelemetryTests
{
    [Fact]
    public void Parse_and_overlay_agree()
    {
        byte[] payload = [0xE8, 0x03, 0x00, 0x00, 0x1B, 0x0A, 0xE4, 0x0C, 0x01];   // 1000 ms, 25.87 C, 3.300 V, OverTemp
        Telemetry a = Telemetry.Parse(payload);
        Assert.Equal(a, Telemetry.ParseOverlay(payload));
        Assert.Equal(TimeSpan.FromSeconds(1), a.Uptime);
        Assert.Equal(25.87, a.TemperatureC, 1e-9);
        Assert.Equal(3.3, a.SupplyV, 1e-9);
        Assert.Equal(TelemetryStatus.OverTemp, a.Status);
    }

    [Fact]
    public void Round_trips_through_the_wire_format()
    {
        var t = new Telemetry(TimeSpan.FromMilliseconds(123456), -12.5, 3.299, TelemetryStatus.UnderVoltage | TelemetryStatus.SensorFault);
        var buf = new byte[Telemetry.WireSize];
        t.WriteTo(buf);
        Assert.Equal(t, Telemetry.Parse(buf));
    }

    [Fact]
    public void Rounds_half_away_from_zero_like_C_lround()
    {
        // 0.125 * 100 is exactly 12.5. Math.Round's default would give 12 (to even); lround gives 13.
        var buf = new byte[Telemetry.WireSize];
        new Telemetry(TimeSpan.Zero, 0.125, 0, TelemetryStatus.None).WriteTo(buf);
        Assert.Equal((short)13, BitConverter.ToInt16(buf, 4));
        new Telemetry(TimeSpan.Zero, -0.125, 0, TelemetryStatus.None).WriteTo(buf);
        Assert.Equal((short)-13, BitConverter.ToInt16(buf, 4));
    }

    [Fact]
    public void Parse_rejects_a_wrong_payload_size()
    {
        Assert.Throws<ArgumentException>(() => Telemetry.Parse(new byte[8]));
    }

    [Fact]
    public void Wire_struct_is_nine_bytes()
    {
        Assert.Equal(9, System.Runtime.InteropServices.Marshal.SizeOf<TelemetryWire>());
    }

    [Fact]
    public void Printed_form_does_not_depend_on_the_current_culture()
    {
        var old = System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("de-DE");
            var t = new Telemetry(TimeSpan.FromSeconds(1.5), 25.31, 3.3, TelemetryStatus.None);
            Assert.Equal("#  4   1.5s  25.31 C 3.300 V", FrameTool.TelemetryPrinter.Format(4, t));
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = old;
        }
    }
}
