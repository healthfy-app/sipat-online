using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Infrastructure.Videos;

/// <summary>Reads at most a number of bytes of the stream it wraps, from where that one is.</summary>
internal sealed class StretchStream : Stream
{
    private readonly Stream inner;
    private readonly long length;
    private long remaining;

    public StretchStream(Stream inner, long length)
    {
        this.inner = inner;
        this.length = length;
        remaining = length;
    }

    /// <summary>
    /// The stretch <paramref name="from"/>..<paramref name="to"/> of a file open on this machine (null from: the whole
    /// file; null to, or one beyond the end: up to the end). The file is closed here when the stretch cannot be given.
    /// </summary>
    /// <exception cref="VideoRangeNotSatisfiableException">The stretch starts at or beyond the end of the file.</exception>
    public static async Task<VideoByteRange> OfAsync(Stream file, long? from, long? to, bool localCopy = false)
    {
        var total = file.Length;
        var first = from ?? 0;
        if (first < 0 || (from is not null && first >= total))
        {
            await file.DisposeAsync();
            throw new VideoRangeNotSatisfiableException(total);
        }

        var last = total == 0 ? -1 : Math.Min(to ?? total - 1, total - 1);
        file.Seek(first, SeekOrigin.Begin);
        return new VideoByteRange(new StretchStream(file, last - first + 1), first, last, total) { FromLocalCopy = localCopy };
    }

    public override bool CanRead => true;
    public override bool CanSeek => false;
    public override bool CanWrite => false;
    public override long Length => length;
    public override long Position { get => length - remaining; set => throw new NotSupportedException(); }

    public override int Read(byte[] buffer, int offset, int count)
    {
        var read = inner.Read(buffer, offset, (int)Math.Min(count, remaining));
        remaining -= read;
        return read;
    }

    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        var read = await inner.ReadAsync(buffer[..(int)Math.Min(buffer.Length, remaining)], cancellationToken);
        remaining -= read;
        return read;
    }

    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
        ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

    public override void Flush() { }
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            inner.Dispose();
        }

        base.Dispose(disposing);
    }

    public override async ValueTask DisposeAsync()
    {
        await inner.DisposeAsync();
        await base.DisposeAsync();
    }
}
