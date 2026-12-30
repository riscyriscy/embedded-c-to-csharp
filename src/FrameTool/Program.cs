using System.IO.Pipes;
using Bench.Protocol.Link;
using FrameTool;

// Stop after a few seconds, or on Ctrl+C (cancellation is cooperative, like a stop flag + event)
using var cts = new CancellationTokenSource(args is ["--serve", ..] ? 5000 : 3000);
Console.CancelKeyPress += (_, e) => { e.Cancel = true; cts.Cancel(); };

try
{
    switch (args)
    {
        // TCP bridge for other clients (e.g. a Unity visualization): serve the simulated device
        // to the first client that connects, on localhost only.
        case ["--serve", var portText, ..] when int.TryParse(portText, out int tcpPort):
            return await Modes.ServeAsync(tcpPort, cts.Token);

        // Play the device end of a serial link: write simulated telemetry to a character device
        case ["--simulate", var path, ..]:
            await using (Stream port = Modes.OpenCharacterDevice(path))
            {
                await new SimulatedDevice(TimeSpan.FromMilliseconds(100)).RunAsync(port, cts.Token);
            }
            return 0;

        // Read frames from a character device (a tty, or one end of a pty pair)
        case ["--port", var path, ..]:
            await using (Stream port = Modes.OpenCharacterDevice(path))
            {
                return await Modes.ReadAsync(port, Console.Out, cts.Token);
            }

        default:
            // An anonymous pipe stands in for a serial port: both are just Streams to the reader
            using (var deviceEnd = new AnonymousPipeServerStream(PipeDirection.Out))
            using (var hostEnd = new AnonymousPipeClientStream(PipeDirection.In, deviceEnd.ClientSafePipeHandle))
            {
                Task device = new SimulatedDevice(TimeSpan.FromMilliseconds(100)).RunAsync(deviceEnd, cts.Token);
                Task<int> host = Modes.ReadAsync(hostEnd, Console.Out, cts.Token);
                await Task.WhenAll(device, host);
                return await host;
            }
    }
}
catch (OperationCanceledException)
{
    // expected on timeout or Ctrl+C
    return 0;
}
