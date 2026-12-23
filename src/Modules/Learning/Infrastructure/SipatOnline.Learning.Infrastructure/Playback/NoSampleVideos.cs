using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Contracts;

namespace SipatOnline.Learning.Infrastructure.Playback;

/// <summary>No lesson plays a sample. A development machine puts its own in this place.</summary>
public sealed class NoSampleVideos : ISampleVideos
{
    public string? AddressOf(string reference) => null;
}
