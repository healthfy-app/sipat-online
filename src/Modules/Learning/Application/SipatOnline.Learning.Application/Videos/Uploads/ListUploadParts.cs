using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Videos.Uploads;

/// <summary>
/// The parts of a video the bucket already holds, so the browser sends only the rest. Joined already, they are all there:
/// an upload that failed at its very end is asked again without sending the file again.
/// </summary>
public sealed class ListUploadParts(ChunkedUploads uploads, IChunkedVideoUploadStore bucket, IDirectVideoUploadStore originals)
    : IUseCase<ListUploadPartsQuery, IReadOnlyList<StoredUploadPart>>
{
    public async Task<Result<IReadOnlyList<StoredUploadPart>>> HandleAsync(ListUploadPartsQuery query, CancellationToken cancellationToken)
    {
        var upload = uploads.Of(query.VideoId, query.UploadId, query.OwnerId);
        if (!upload.IsSuccess) return upload.Error;
        if (await bucket.ListPartsAsync(query.VideoId, upload.Value, cancellationToken) is { } parts)
            return Result<IReadOnlyList<StoredUploadPart>>.Success(parts);
        return await originals.InspectAsync(query.VideoId, cancellationToken) is { } joined
            ? Result<IReadOnlyList<StoredUploadPart>>.Success(
                VideoUploadParts.SizesFor(joined.SizeBytes).Select((size, index) => new StoredUploadPart(index + 1, size)).ToArray())
            : VideoErrors.UploadNotFound;
    }
}
