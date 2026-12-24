using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Videos.Uploads;

/// <summary>
/// Joins the parts into the original. Asked again after a lost answer, it succeeds when the original is already there;
/// <see cref="CompleteVideoUpload"/> then checks it and registers the video.
/// </summary>
public sealed class FinishChunkedUpload(ChunkedUploads uploads, IChunkedVideoUploadStore bucket, IDirectVideoUploadStore originals)
    : IUseCase<FinishChunkedUploadCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(FinishChunkedUploadCommand command, CancellationToken cancellationToken)
    {
        var upload = uploads.Of(command.VideoId, command.UploadId, command.OwnerId);
        if (!upload.IsSuccess) return upload.Error;
        return await bucket.FinishAsync(command.VideoId, upload.Value, cancellationToken)
            || await originals.InspectAsync(command.VideoId, cancellationToken) is not null
                ? Done.Success
                : VideoErrors.UploadNotFound;
    }
}
