using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Videos.Pictures;

/// <summary>The picture of a video of the library.</summary>
public sealed class GetVideoPicture(IVideoPictureStore pictures) : IUseCase<GetVideoPictureQuery, VideoPicture>
{
    public async Task<Result<VideoPicture>> HandleAsync(GetVideoPictureQuery query, CancellationToken cancellationToken) =>
        await pictures.FindAsync(query.VideoId, cancellationToken) is { } picture
            ? Result<VideoPicture>.Success(picture)
            : VideoErrors.PictureNotFound;
}
