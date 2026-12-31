using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Learning.Application.Videos.Trainings;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Videos;

/// <summary>The videos of the library, read: all of them for the operation; in a company, the operation's and its own.</summary>
public interface IVideoLibraryReads
{
    Task<PlatformCourseVideo?> FindAsync(Guid videoId, CancellationToken cancellationToken);

    /// <summary>The videos among these that exist, in one reading however many they are; the missing ones are left out.</summary>
    Task<IReadOnlyList<PlatformCourseVideo>> FindManyAsync(IReadOnlyCollection<Guid> videoIds, CancellationToken cancellationToken);

    /// <summary>The YouTube or Vimeo video already in the library, by its id there.</summary>
    Task<PlatformCourseVideo?> FindExternalAsync(VideoProvider provider, string externalId, CancellationToken cancellationToken);

    /// <summary>The library: every video but the ones still being sent, newest first.</summary>
    Task<IReadOnlyList<PlatformLibraryVideo>> ListAsync(CancellationToken cancellationToken);

    /// <summary>Videos the browser is still sending, opened at or after <paramref name="since"/>, newest first.</summary>
    Task<IReadOnlyList<PlatformCourseVideo>> ListUploadingAsync(DateTimeOffset since, CancellationToken cancellationToken);

    /// <summary>The trainings that have a video, the ones <see cref="PlatformLibraryVideo.CourseCount"/> counts.</summary>
    Task<Page<TrainingWithVideo>> TrainingsAsync(Guid videoId, ListAsked list, CancellationToken cancellationToken);

    /// <summary>Where a video is still used, so it is only deleted when nothing depends on it.</summary>
    Task<VideoUsage> UsageAsync(Guid videoId, CancellationToken cancellationToken);
}
