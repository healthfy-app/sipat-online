using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Participation;

/// <summary>Where the picture of a video of a day is.</summary>
public static class LessonPicture
{
    /// <summary>YouTube's own, or the one we keep of our video (chosen for it, or a frame taken when it was converted); null without either.</summary>
    public static string? Address(DeliveredLesson lesson) =>
        LessonReference.TryParseExternal(lesson.Reference, out var provider, out var externalId)
            ? provider == VideoProvider.YouTube ? $"https://i.ytimg.com/vi/{externalId}/hqdefault.jpg" : null
            : lesson.PictureUpdatedAt is { } changedAt ? $"/api/learning/lessons/{lesson.Id:D}/thumbnail?v={changedAt.ToUnixTimeMilliseconds()}"
            : null;
}
