using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Lessons;

/// <summary>The picture of the lesson's video, as the library shows it.</summary>
public sealed class GetLessonThumbnail(LessonAccess access, ILessonMediaStore store) : IUseCase<LessonThumbnailQuery, LessonThumbnail>
{
    public async Task<Result<LessonThumbnail>> HandleAsync(LessonThumbnailQuery query, CancellationToken cancellationToken)
    {
        var media = await access.MediaAsync(query.LessonId, cancellationToken);
        if (!media.IsSuccess) return media.Error;
        return await store.FindThumbnailAsync(media.Value.VideoId, cancellationToken) is { } picture
            ? Result<LessonThumbnail>.Success(picture)
            : LessonMediaErrors.NoPicture;
    }
}
