using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>A video sent through the API in one form: stored (or left for the conversion) and put in the library.</summary>
public sealed class VideoUpload(
    CatalogAccess access,
    NewVideos newVideos,
    IVideoConversionQueue conversionQueue,
    IPlatformCourseVideoStorage videoStorage)
{
    public async Task<Result<PlatformCourseVideo>> AddAsync(
        Guid? courseId,
        string? title,
        long durationMilliseconds,
        Stream content,
        string contentType,
        long declaredSize,
        CancellationToken cancellationToken, Guid? ownerTenantId = null)
    {
        var permission = courseId is null ? access.Allowed(CatalogPermission.SendVideos, ownerTenantId) : access.Operation();
        if (!permission.IsSuccess)
        {
            return Result<PlatformCourseVideo>.Failure(permission.Error);
        }

        var details = await newVideos.ValidateAsync(courseId, title, durationMilliseconds, cancellationToken);
        if (!details.IsSuccess)
        {
            return Result<PlatformCourseVideo>.Failure(details.Error);
        }

        var (normalizedTitle, actorId) = details.Value;
        var videoId = Guid.NewGuid();
        var converts = newVideos.Converts;
        var storageResult = converts
            ? await conversionQueue.SaveSourceAsync(videoId, content, contentType, declaredSize, cancellationToken)
            : await videoStorage.SaveAsync(videoId, content, contentType, declaredSize, cancellationToken);
        if (!storageResult.IsSuccess)
        {
            return Result<PlatformCourseVideo>.Failure(storageResult.Error);
        }

        var video = new PlatformCourseVideo(
            videoId,
            normalizedTitle,
            storageResult.Value.ContentType,
            storageResult.Value.SizeBytes,
            durationMilliseconds,
            access.Now,
            [],
            Status: converts ? PlatformVideoStatus.Processing : PlatformVideoStatus.Ready, OwnerTenantId: ownerTenantId);

        var metadataPersisted = false;
        try
        {
            await newVideos.RegisterAsync(video, courseId, actorId, replacesUploading: false, cancellationToken);
            metadataPersisted = true;
        }
        finally
        {
            if (!metadataPersisted)
            {
                if (converts)
                {
                    await conversionQueue.DiscardSourceAsync(videoId, CancellationToken.None);
                }
                else
                {
                    await videoStorage.DeleteAsync(videoId, CancellationToken.None);
                }
            }
        }

        return Result<PlatformCourseVideo>.Success(video);
    }
}
