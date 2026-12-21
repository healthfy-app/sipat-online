using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;
using static SipatOnline.Learning.Application.Catalog.CatalogErrors;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>
/// A video the browser sends in parts straight to the storage: after a lost connection or a reload it resumes from the
/// parts the bucket already holds. <see cref="DirectVideoUpload.CompleteAsync"/> then checks it and registers the video.
/// </summary>
public sealed class ChunkedVideoUpload(
    CatalogAccess access,
    NewVideos newVideos,
    IDirectVideoUploadStore directUploads,
    IPlatformCourseCatalogStore catalogStore)
{
    /// <summary>
    /// Part of a chunked upload: a dropped connection costs at most this much. R2 wants every part but the last
    /// the same size and at least 5 MiB; 2 GB is 128 parts.
    /// </summary>
    public const long PartSizeBytes = 16L * 1024 * 1024;

    /// <summary>How many part links one call signs.</summary>
    public const int MaximumSignedPartsPerCall = 32;

    private const int MaximumUploadIdLength = 1024;

    /// <summary>
    /// Opens a chunked upload. A null ticket means direct upload is off: use the multipart form.
    /// </summary>
    /// <remarks>
    /// With a <paramref name="title"/>, the video shows up in the library as "Uploading" right away, so other
    /// operators see it is coming; <see cref="DirectVideoUpload.CompleteAsync"/> turns it into the real video.
    /// </remarks>
    public async Task<Result<ChunkedUploadOpening>> StartAsync(
        string? contentType,
        long sizeBytes,
        CancellationToken cancellationToken,
        string? title = null,
        long? durationMilliseconds = null)
    {
        var permission = access.Allowed(CatalogPermission.SendVideos, access.CurrentCompanyId);
        if (!permission.IsSuccess)
        {
            return Result<ChunkedUploadOpening>.Failure(permission.Error);
        }

        if (!VideoUploadRules.IsVideoContentType(contentType))
        {
            return Failure<ChunkedUploadOpening>(VideoTypeInvalidCode, VideoTypeInvalidMessage);
        }

        if (sizeBytes is < 1 or > VideoUploadRules.MaximumSizeBytes)
        {
            return Failure<ChunkedUploadOpening>(VideoSizeInvalidCode, VideoSizeInvalidMessage);
        }

        if (!directUploads.IsEnabled)
        {
            return Result<ChunkedUploadOpening>.Success(new ChunkedUploadOpening(null));
        }

        var videoId = Guid.NewGuid();
        var uploadId = await directUploads.StartMultipartAsync(videoId, contentType!, cancellationToken);
        var partCount = (int)((sizeBytes + PartSizeBytes - 1) / PartSizeBytes);
        if (!string.IsNullOrWhiteSpace(title))
        {
            var details = await newVideos.ValidateAsync(null, title, Math.Max(durationMilliseconds ?? 1, 1), cancellationToken);
            if (details.IsSuccess)
            {
                await catalogStore.AddVideoAsync(
                    new PlatformCourseVideo(
                        videoId,
                        details.Value.Title,
                        contentType!,
                        sizeBytes,
                        Math.Max(durationMilliseconds ?? 1, 1),
                        access.Now,
                        [],
                        Status: PlatformVideoStatus.Uploading),
                    null,
                    cancellationToken);
            }
        }

        return Result<ChunkedUploadOpening>.Success(new ChunkedUploadOpening(
            new ChunkedUploadStart(videoId, uploadId, PartSizeBytes, partCount)));
    }

    public Result<IReadOnlyList<SignedUploadPart>> SignParts(
        Guid videoId,
        string? uploadId,
        IReadOnlyList<int>? partNumbers)
    {
        var check = Check(videoId, uploadId);
        if (!check.IsSuccess)
        {
            return Result<IReadOnlyList<SignedUploadPart>>.Failure(check.Error);
        }

        var lastPart = (int)((VideoUploadRules.MaximumSizeBytes + PartSizeBytes - 1) / PartSizeBytes);
        if (partNumbers is null || partNumbers.Count is < 1 or > MaximumSignedPartsPerCall
            || partNumbers.Any(number => number < 1 || number > lastPart))
        {
            return Failure<IReadOnlyList<SignedUploadPart>>(
                "learning.platform_course.upload_parts_invalid",
                "As partes pedidas para o envio são inválidas.");
        }

        return Result<IReadOnlyList<SignedUploadPart>>.Success(
            directUploads.SignParts(videoId, uploadId!, partNumbers.Distinct().ToArray(), CatalogLinkLifetimes.UploadPart));
    }

    public async Task<Result<IReadOnlyList<StoredUploadPart>>> ListPartsAsync(
        Guid videoId,
        string? uploadId,
        CancellationToken cancellationToken)
    {
        var check = Check(videoId, uploadId);
        if (!check.IsSuccess)
        {
            return Result<IReadOnlyList<StoredUploadPart>>.Failure(check.Error);
        }

        var parts = await directUploads.ListPartsAsync(videoId, uploadId!, cancellationToken);
        return parts is null
            ? UploadNotFound<IReadOnlyList<StoredUploadPart>>()
            : Result<IReadOnlyList<StoredUploadPart>>.Success(parts);
    }

    /// <summary>
    /// Joins the parts into the original. Asked again after a lost answer, it succeeds when the original is already
    /// there; <see cref="DirectVideoUpload.CompleteAsync"/> then checks it and registers the video.
    /// </summary>
    public async Task<Result<bool>> FinishAsync(
        Guid videoId,
        string? uploadId,
        CancellationToken cancellationToken)
    {
        var check = Check(videoId, uploadId);
        if (!check.IsSuccess)
        {
            return check;
        }

        if (await directUploads.FinishMultipartAsync(videoId, uploadId!, cancellationToken)
            || await directUploads.InspectAsync(videoId, cancellationToken) is not null)
        {
            return Result<bool>.Success(true);
        }

        return UploadNotFound<bool>();
    }

    public async Task<Result<bool>> AbortAsync(
        Guid videoId,
        string? uploadId,
        CancellationToken cancellationToken)
    {
        var check = Check(videoId, uploadId);
        if (!check.IsSuccess)
        {
            return check;
        }

        await directUploads.AbortMultipartAsync(videoId, uploadId!, cancellationToken);
        await catalogStore.DeleteUploadingVideoAsync(videoId, cancellationToken);
        return Result<bool>.Success(true);
    }

    private Result<bool> Check(Guid videoId, string? uploadId)
    {
        var permission = access.Allowed(CatalogPermission.SendVideos, access.CurrentCompanyId);
        if (!permission.IsSuccess)
        {
            return Result<bool>.Failure(permission.Error);
        }

        if (!directUploads.IsEnabled || videoId == Guid.Empty || string.IsNullOrWhiteSpace(uploadId)
            || uploadId.Length > MaximumUploadIdLength)
        {
            return UploadNotFound<bool>();
        }

        return Result<bool>.Success(true);
    }
}
