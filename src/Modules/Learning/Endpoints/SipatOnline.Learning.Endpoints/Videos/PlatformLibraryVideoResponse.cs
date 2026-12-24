using SipatOnline.Learning.Application.Videos;

namespace SipatOnline.Learning.Endpoints.Videos;

/// <summary>A video of the library, and in how many trainings it is.</summary>
public sealed record PlatformLibraryVideoResponse(PlatformCourseVideoResponse Video, int CourseCount)
{
    public static PlatformLibraryVideoResponse From(PlatformLibraryVideo item) =>
        new(PlatformCourseVideoResponse.From(item.Video), item.CourseCount);
}
