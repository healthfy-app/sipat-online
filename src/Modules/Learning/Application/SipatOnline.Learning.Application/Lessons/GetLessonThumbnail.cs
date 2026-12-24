using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Videos.Pictures;

namespace SipatOnline.Learning.Application.Lessons;

/// <summary>The picture of the lesson's video, as the library shows it.</summary>
public sealed class GetLessonThumbnail(LessonAccess access, IVideoPictureStore pictures) : IUseCase<LessonThumbnailQuery, VideoPicture>
{
    public async Task<Result<VideoPicture>> HandleAsync(LessonThumbnailQuery query, CancellationToken cancellationToken)
    {
        var media = await access.MediaAsync(query.LessonId, cancellationToken);
        if (!media.IsSuccess) return media.Error;
        return await pictures.FindAsync(media.Value.VideoId, cancellationToken) is { } picture
            ? Result<VideoPicture>.Success(picture)
            : LessonMediaErrors.NoPicture;
    }
}
