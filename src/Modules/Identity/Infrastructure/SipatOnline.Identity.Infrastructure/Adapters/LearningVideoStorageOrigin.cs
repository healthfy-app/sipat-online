using SipatOnline.Identity.Application.Sessions;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Identity.Infrastructure.Adapters;

/// <summary>Reads the address of the video storage from Learning. It is no secret: every link to a video shows it.</summary>
public sealed class LearningVideoStorageOrigin(IPlatformCourseVideoStorage storage) : IVideoStorageOrigin
{
    public string? Origin => storage.PlaybackOrigin?.GetLeftPart(UriPartial.Authority);
}
