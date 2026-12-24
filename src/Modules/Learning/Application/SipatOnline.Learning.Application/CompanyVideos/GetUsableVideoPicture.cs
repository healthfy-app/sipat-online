using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Application.Videos.Pictures;

namespace SipatOnline.Learning.Application.CompanyVideos;

/// <summary>The picture of a video the company can use, the way its cards and its editor ask for it.</summary>
public sealed class GetUsableVideoPicture(BlockedVideos blocked, IVideoPictureStore pictures) : IUseCase<GetUsableVideoPictureQuery, VideoPicture>
{
    public async Task<Result<VideoPicture>> HandleAsync(GetUsableVideoPictureQuery query, CancellationToken cancellationToken) =>
        !(await blocked.ListAsync(cancellationToken)).Contains(query.VideoId)
            && await pictures.FindAsync(query.VideoId, cancellationToken) is { } picture
                ? Result<VideoPicture>.Success(picture)
                : VideoErrors.PictureNotFound;
}
