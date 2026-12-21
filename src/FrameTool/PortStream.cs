namespace FrameTool;

/// <summary>
/// A character device opened with FileStream. A blocked read() on a tty or pty does not return when a
/// CancellationToken fires, so ReadAsync races the read against the token with WaitAsync. The read that
/// loses the race stays blocked on a pool thread until the process exits or data arrives; it is
/// abandoned, not stopped, so a port stream is opened once and used until shutdown.
/// </summary>
internal sealed class PortStream(string path) : Stream
{
    private readonly FileStream _file =
        new(path, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite, bufferSize: 1, useAsync: false);

    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken ct = default) =>
        await _file.ReadAsync(buffer, CancellationToken.None).AsTask().WaitAsync(ct);

    public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken ct = default) =>
        _file.WriteAsync(buffer, ct);

    public override Task FlushAsync(CancellationToken ct) => _file.FlushAsync(ct);
    public override void Flush() => _file.Flush();
    public override int Read(byte[] buffer, int offset, int count) => _file.Read(buffer, offset, count);
    public override void Write(byte[] buffer, int offset, int count) => _file.Write(buffer, offset, count);
    public override bool CanRead => true;
    public override bool CanSeek => false;
    public override bool CanWrite => true;
    public override long Length => throw new NotSupportedException();
    public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _file.Dispose();
        }
        base.Dispose(disposing);
    }
}
