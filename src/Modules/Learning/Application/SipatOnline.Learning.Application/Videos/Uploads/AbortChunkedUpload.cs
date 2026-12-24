using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Videos.Uploads;

/// <summary>Gives an upload up: its parts leave the bucket and its "Uploading" entry leaves the library.</summary>
public sealed class AbortChunkedUpload(
    ChunkedUploads uploads, IChunkedVideoUploadStore bucket, IVideoLibraryStore library, CatalogAccess access, AuditedChange changes)
    : IUseCase<AbortChunkedUploadCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(AbortChunkedUploadCommand command, CancellationToken cancellationToken)
    {
        var upload = uploads.Of(command.VideoId, command.UploadId, command.OwnerId);
        if (!upload.IsSuccess) return upload.Error;
        await bucket.AbortAsync(command.VideoId, upload.Value, cancellationToken);
        var left = await changes.RunAsync(
            async token => Result<bool>.Success(await library.DeleteUploadingAsync(command.VideoId, token)),
            // one that had no entry in the library is only parts in the bucket: nobody saw it
            removed => removed ? [access.Line("learning.platform_course.video_upload_given_up", "platform_course_video", command.VideoId)] : [],
            cancellationToken);
        return left.AsDone();
    }
}
