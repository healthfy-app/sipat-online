using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Videos;

/// <summary>
/// The video a change of name or picture is about: any of the library for the operation; for a company, its own only. And
/// the change itself, together with its line in the audit.
/// </summary>
public sealed class ChangeableVideos(CatalogAccess access, IVideoLibraryReads library, AuditedChange changes)
{
    public Task<Result<T>> ChangeAsync<T>(
        Guid videoId, string action, Func<CancellationToken, Task<Result<T>>> change, CancellationToken cancellationToken)
        where T : notnull =>
        changes.RunAsync(change, _ => access.Line(action, "platform_course_video", videoId), cancellationToken);

    /// <summary>Another company's video is answered as one that does not exist.</summary>
    public async Task<Result<PlatformCourseVideo>> FindAsync(Guid videoId, Guid? ownerId, CancellationToken cancellationToken)
    {
        if (ownerId is null && access.Operation() is { IsSuccess: false } refused) return refused.Error;
        var video = await library.FindAsync(videoId, cancellationToken);
        return video is null || (ownerId is not null && video.OwnerTenantId != ownerId)
            ? VideoErrors.NotFound
            : Result<PlatformCourseVideo>.Success(video);
    }
}
