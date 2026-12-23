using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Videos;

/// <summary>Gives an upload up: its parts leave the bucket and its "Uploading" entry leaves the library.</summary>
public sealed class AbortChunkedUpload(ChunkedUploads uploads, IChunkedVideoUploadStore bucket, IVideoLibraryStore library)
    : IUseCase<AbortChunkedUploadCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(AbortChunkedUploadCommand command, CancellationToken cancellationToken)
    {
        var upload = uploads.Of(command.VideoId, command.UploadId, command.OwnerId);
        if (!upload.IsSuccess) return upload.Error;
        await bucket.AbortAsync(command.VideoId, upload.Value, cancellationToken);
        await library.DeleteUploadingAsync(command.VideoId, cancellationToken);
        return Done.Success;
    }
}
