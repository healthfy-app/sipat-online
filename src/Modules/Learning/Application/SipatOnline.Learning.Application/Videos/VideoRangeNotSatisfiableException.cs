namespace SipatOnline.Learning.Application.Videos;

/// <summary>The stretch asked for starts at or beyond the end of the file. <see cref="TotalLength"/> is the size of the file, when the storage tells it.</summary>
public sealed class VideoRangeNotSatisfiableException(long? totalLength)
    : Exception("A faixa pedida começa depois do fim do arquivo.")
{
    public long? TotalLength { get; } = totalLength;
}
