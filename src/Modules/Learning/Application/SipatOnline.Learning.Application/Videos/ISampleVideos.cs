namespace SipatOnline.Learning.Application.Videos;

/// <summary>The public videos the trainings of a development machine play. On a real platform there is none.</summary>
public interface ISampleVideos
{
    /// <summary>Where the sample a lesson names is, for a frame of it; null for any other video.</summary>
    string? AddressOf(string reference);
}
