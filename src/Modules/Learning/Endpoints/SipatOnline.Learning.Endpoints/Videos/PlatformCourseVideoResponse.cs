using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Endpoints.Videos;

/// <summary>A video as the pages of the catalog, of the editor and of the company's videos read it.</summary>
public sealed record PlatformCourseVideoResponse(
    Guid Id,
    string Title,
    string ContentType,
    long SizeBytes,
    long DurationMilliseconds,
    DateTimeOffset CreatedAt,
    string FileUrl,
    IReadOnlyList<VideoCheckpointDto> Checkpoints,
    Guid? LessonId = null,
    string? LibraryTitle = null,
    string Status = "Ready",
    string? ProcessingError = null,
    bool HasSd480 = false,
    string Provider = "Sipat",
    string? ExternalId = null,
    bool HasFhd1080 = false,
    string? ThumbnailUrl = null)
{
    public static PlatformCourseVideoResponse From(PlatformCourseVideo video) =>
        new(
            video.Id,
            video.Title,
            video.ContentType,
            video.SizeBytes,
            video.DurationMilliseconds,
            video.CreatedAt,
            // a YouTube or Vimeo video plays from there: there is no file of it here
            video.Provider == VideoProvider.Sipat ? VideoAddresses.File(video.Id) : string.Empty,
            video.Checkpoints.Select(item => new VideoCheckpointDto(item.TimeMilliseconds, item.ModuleId)).ToArray(),
            video.LessonId,
            video.LibraryTitle,
            video.Status.ToString(),
            video.ProcessingError,
            video.HasSd480,
            video.Provider.ToString(),
            video.ExternalId,
            video.HasFhd1080,
            video.ThumbnailUpdatedAt is { } changedAt ? VideoAddresses.Picture(video.Id, changedAt) : null);
}
