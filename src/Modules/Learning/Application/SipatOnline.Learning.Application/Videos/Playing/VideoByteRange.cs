namespace SipatOnline.Learning.Application.Videos.Playing;

/// <summary>A stretch of a video file. <paramref name="To"/> is inclusive. Disposing it ends the read at the storage.</summary>
public sealed record VideoByteRange(Stream Content, long From, long To, long TotalLength, IDisposable? Owner = null) : IAsyncDisposable
{
    public long Length => To - From + 1;

    /// <summary>True when it comes from the copy this machine keeps of the storage, not from the storage itself.</summary>
    public bool FromLocalCopy { get; init; }

    public async ValueTask DisposeAsync()
    {
        await Content.DisposeAsync();
        Owner?.Dispose();
    }
}
