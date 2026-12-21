using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;
using static SipatOnline.Learning.Application.Catalog.CatalogErrors;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>
/// A video the browser sends straight to the storage: a presigned PUT to start, and the check of what arrived before it
/// joins the library.
/// </summary>
public sealed class DirectVideoUpload(
    CatalogAccess access,
    NewVideos newVideos,
    IDirectVideoUploadStore directUploads,
    IPlatformCourseVideoStorage videoStorage)
{
    /// <summary>
    /// Says how the operator sends a video. With direct upload on, issues a new video id and a presigned PUT for it;
    /// nothing is stored until <see cref="CompleteAsync"/> verifies what the browser sent.
    /// </summary>
    public async Task<Result<DirectUploadStart>> StartAsync(
        string? contentType,
        long sizeBytes,
        CancellationToken cancellationToken)
    {
        var permission = access.Allowed(CatalogPermission.SendVideos, access.CurrentCompanyId);
        if (!permission.IsSuccess)
        {
            return Result<DirectUploadStart>.Failure(permission.Error);
        }

        if (!VideoUploadRules.IsVideoContentType(contentType))
        {
            return Failure<DirectUploadStart>(VideoTypeInvalidCode, VideoTypeInvalidMessage);
        }

        if (sizeBytes is < 1 or > VideoUploadRules.MaximumSizeBytes)
        {
            return Failure<DirectUploadStart>(VideoSizeInvalidCode, VideoSizeInvalidMessage);
        }

        if (!directUploads.IsEnabled)
        {
            return Result<DirectUploadStart>.Success(new DirectUploadStart(DirectUploadStart.Multipart, null));
        }

        var ticket = await directUploads.CreateAsync(Guid.NewGuid(), contentType!, CatalogLinkLifetimes.DirectUpload, cancellationToken);
        return Result<DirectUploadStart>.Success(new DirectUploadStart(DirectUploadStart.Direct, ticket));
    }

    /// <summary>
    /// Registers what the browser uploaded for <paramref name="videoId"/> after checking that it exists, fits the size
    /// limit and starts like the declared format. An object that fails the checks is deleted.
    /// </summary>
    public async Task<Result<PlatformCourseVideo>> CompleteAsync(
        Guid videoId,
        Guid? courseId,
        string? title,
        long durationMilliseconds,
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

        if (!directUploads.IsEnabled || videoId == Guid.Empty)
        {
            return UploadNotFound<PlatformCourseVideo>();
        }

        // Checked before the bucket: without conversion the first complete already moved the upload away.
        // the "Uploading" entry opened with the upload is replaced below; anything else means it was completed
        var opened = await newVideos.FindAsync(videoId, cancellationToken);
        if (opened is not null && opened.Status != PlatformVideoStatus.Uploading)
        {
            return Failure<PlatformCourseVideo>(
                "learning.platform_course.upload_already_completed",
                "Este envio já foi concluído.");
        }

        var uploaded = await directUploads.InspectAsync(videoId, cancellationToken);
        if (uploaded is null)
        {
            return UploadNotFound<PlatformCourseVideo>();
        }

        if (uploaded.SizeBytes is < 1 or > VideoUploadRules.MaximumSizeBytes)
        {
            await directUploads.DeleteAsync(videoId, CancellationToken.None);
            return Failure<PlatformCourseVideo>(VideoSizeInvalidCode, VideoSizeInvalidMessage);
        }

        if (!VideoUploadRules.IsVideoContentType(uploaded.ContentType)
            || !VideoUploadRules.HasSignature(uploaded.Header, uploaded.ContentType))
        {
            await directUploads.DeleteAsync(videoId, CancellationToken.None);
            return Failure<PlatformCourseVideo>(
                "learning.platform_course.video_content_invalid",
                "O arquivo não corresponde ao formato de vídeo informado.");
        }

        var (normalizedTitle, actorId) = details.Value;
        // With conversion on, the upload already sits where the conversion reads the original from.
        var converts = newVideos.Converts;
        var video = new PlatformCourseVideo(
            videoId,
            normalizedTitle,
            uploaded.ContentType,
            uploaded.SizeBytes,
            durationMilliseconds,
            access.Now,
            [],
            Status: converts ? PlatformVideoStatus.Processing : PlatformVideoStatus.Ready, OwnerTenantId: ownerTenantId);

        var metadataPersisted = false;
        try
        {
            if (!converts)
            {
                await directUploads.PromoteAsync(videoId, uploaded.ContentType, cancellationToken);
            }

            await newVideos.RegisterAsync(video, courseId, actorId, replacesUploading: opened is not null, cancellationToken);
            metadataPersisted = true;
        }
        finally
        {
            // A concurrent complete of the same id may have registered it meanwhile: its files must stay.
            if (!metadataPersisted && !await newVideos.IsRegisteredAsync(videoId))
            {
                await directUploads.DeleteAsync(videoId, CancellationToken.None);
                if (!converts)
                {
                    await videoStorage.DeleteAsync(videoId, CancellationToken.None);
                }
            }
        }

        return Result<PlatformCourseVideo>.Success(video);
    }
}
