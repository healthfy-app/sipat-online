namespace SipatOnline.Learning.Application.Videos.Playing;

/// <summary>The stretch asked for starts at or beyond the end of the file. <see cref="TotalLength"/> is the size of the file, when the storage tells it.</summary>
public sealed class VideoRangeNotSatisfiableException(long? totalLength)
    : Exception("The stretch asked for starts after the end of the file.")
{
    public long? TotalLength { get; } = totalLength;
}
