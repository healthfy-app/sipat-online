using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Videos;

/// <summary>The video a change of name or picture is about: any of the library for the operation; for a company, its own only.</summary>
public sealed class ChangeableVideos(CatalogAccess access, IVideoLibraryReads library)
{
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
