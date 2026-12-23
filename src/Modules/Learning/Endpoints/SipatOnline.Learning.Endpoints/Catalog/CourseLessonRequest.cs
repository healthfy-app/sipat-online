using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Endpoints.Catalog;

public sealed record CourseLessonRequest(Guid? Id, string? Title, string? Description, IReadOnlyList<CourseLessonVideoRequest>? Videos)
{
    internal CourseLessonDraft ToDraft() => new(
        Id, Title ?? string.Empty, Description,
        (Videos ?? []).Select(video => new CourseLessonVideoDraft(video.VideoId, video.Title)).ToArray());
}
