using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Videos.Uploads;

/// <summary>The links the browser sends the next parts of a video to.</summary>
public sealed class SignUploadParts(ChunkedUploads uploads, IChunkedVideoUploadStore bucket, VideoLinkOptions options)
    : IUseCase<SignUploadPartsCommand, IReadOnlyList<SignedUploadPart>>
{
    public Task<Result<IReadOnlyList<SignedUploadPart>>> HandleAsync(SignUploadPartsCommand command, CancellationToken cancellationToken) =>
        Task.FromResult(uploads.Of(command.VideoId, command.UploadId, command.OwnerId).Bind(uploadId => Sign(command, uploadId)));

    private Result<IReadOnlyList<SignedUploadPart>> Sign(SignUploadPartsCommand command, string uploadId) =>
        VideoUploadParts.CanSign(command.PartNumbers)
            ? Result<IReadOnlyList<SignedUploadPart>>.Success(
                bucket.SignParts(command.VideoId, uploadId, command.PartNumbers!.Distinct().ToArray(), options.UploadPart))
            : VideoErrors.UploadPartsInvalid;
}
