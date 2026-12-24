using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Videos.Playing;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Videos.Uploads;

/// <summary>
/// Registers what the browser sent straight to the bucket, after checking that it exists, fits the size limit and starts
/// like the declared format. An object that fails the checks is deleted.
/// </summary>
public sealed class CompleteVideoUpload(
    VideoAcceptance acceptance, NewVideos newVideos, IVideoLibraryReads library, IDirectVideoUploadStore bucket, IPlatformCourseVideoStorage storage)
    : IUseCase<CompleteVideoUploadCommand, PlatformCourseVideo>
{
    public async Task<Result<PlatformCourseVideo>> HandleAsync(CompleteVideoUploadCommand command, CancellationToken cancellationToken)
    {
        var accepted = await acceptance.AcceptAsync(command.Details, cancellationToken);
        if (!accepted.IsSuccess) return accepted.Error;
        if (!bucket.IsEnabled || command.VideoId == Guid.Empty) return VideoErrors.UploadNotFound;

        // checked before the bucket: without conversion the first complete already moved the upload away.
        // the "Uploading" entry opened with the upload is replaced below; anything else means it was completed
        var opened = await library.FindAsync(command.VideoId, cancellationToken);
        if (opened is not null && opened.Status != PlatformVideoStatus.Uploading) return VideoErrors.UploadAlreadyCompleted;
        if (await bucket.InspectAsync(command.VideoId, cancellationToken) is not { } uploaded) return VideoErrors.UploadNotFound;
        if (VideoFileCheck.Refuse(uploaded) is { } refused)
        {
            await bucket.DeleteAsync(command.VideoId, CancellationToken.None);
            return refused;
        }

        var (promoted, registered) = (false, false);
        try
        {
            // with conversion on, the upload already sits where the conversion reads the original from
            if (!newVideos.Converts)
            {
                await bucket.PromoteAsync(command.VideoId, uploaded.ContentType, cancellationToken);
                promoted = true;
                await bucket.DeleteAsync(command.VideoId, cancellationToken);
            }

            var video = await newVideos.RegisterAsync(
                command.VideoId, accepted.Value, new StoredPlatformVideo(uploaded.ContentType, uploaded.SizeBytes), opened is not null, cancellationToken);
            registered = video.IsSuccess;
            return video;
        }
        finally
        {
            if (!registered) await DiscardAsync(command.VideoId, promoted);
        }
    }

    /// <summary>
    /// The files of a video that did not reach the library. A concurrent complete of the same id may have registered it
    /// meanwhile, or be about to: the video it registered keeps its files, and the one it moved is not this one's to delete.
    /// </summary>
    private async Task DiscardAsync(Guid videoId, bool promoted)
    {
        if (await IsRegisteredAsync(videoId)) return;
        await bucket.DeleteAsync(videoId, CancellationToken.None);
        if (promoted) await storage.DeleteAsync(videoId, CancellationToken.None);
    }

    private async Task<bool> IsRegisteredAsync(Guid videoId)
    {
        try
        {
            return await library.FindAsync(videoId, CancellationToken.None) is not null;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            // cleanup after a failure: when the lookup fails too, the upload is treated as orphaned
            return false;
        }
    }
}
