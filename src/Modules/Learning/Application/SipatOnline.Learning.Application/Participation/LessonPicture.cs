using SipatOnline.Learning.Application.Playback;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Participation;

namespace SipatOnline.Learning.Application.Participation;

/// <summary>Where the picture of a video of a day is.</summary>
public static class LessonPicture
{
    /// <summary>YouTube's own, or the one we keep of our video (chosen for it, or a frame taken when it was converted); null without either.</summary>
    public static string? Address(DeliveredLesson lesson) =>
        LessonReference.TryParseExternal(lesson.Reference, out _, out _) ? VideoLook.ExternalPicture(lesson.Reference)
            : lesson.PictureUpdatedAt is { } changedAt ? LessonAddresses.Picture(lesson.Id, changedAt)
            : null;
}
