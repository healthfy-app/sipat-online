namespace SipatOnline.Learning.Infrastructure.Videos;

/// <summary>A validated upload waiting in a temporary file; disposing deletes the file, if it was not given a place of its own.</summary>
internal sealed class StagedVideoUpload(string path, long sizeBytes) : IDisposable
{
    public string Path { get; } = path;

    public long SizeBytes { get; } = sizeBytes;

    public void Dispose() => File.Delete(Path);
}
