using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Videos.Uploads;

/// <summary>The parts of a video the bucket already holds, so the browser sends only the rest.</summary>
public sealed class ListUploadParts(ChunkedUploads uploads, IChunkedVideoUploadStore bucket)
    : IUseCase<ListUploadPartsQuery, IReadOnlyList<StoredUploadPart>>
{
    public async Task<Result<IReadOnlyList<StoredUploadPart>>> HandleAsync(ListUploadPartsQuery query, CancellationToken cancellationToken)
    {
        var upload = uploads.Of(query.VideoId, query.UploadId, query.OwnerId);
        if (!upload.IsSuccess) return upload.Error;
        return await bucket.ListPartsAsync(query.VideoId, upload.Value, cancellationToken) is { } parts
            ? Result<IReadOnlyList<StoredUploadPart>>.Success(parts)
            : VideoErrors.UploadNotFound;
    }
}
