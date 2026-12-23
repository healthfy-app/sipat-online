using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Contracts;

namespace SipatOnline.Learning.Infrastructure.Videos;

/// <summary>The address of the storage of the videos. It is no secret: every link to a video shows it.</summary>
public sealed class VideoFileHost(IPlatformCourseVideoStorage storage) : IVideoFileHost
{
    public string? Origin => storage.PlaybackOrigin?.GetLeftPart(UriPartial.Authority);
}
