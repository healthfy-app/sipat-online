using SipatOnline.Learning.Application.Subjects;

namespace SipatOnline.Learning.Endpoints.Subjects;

public sealed record VideoSubjectsResponse(Guid VideoId, IReadOnlyList<Guid> SubjectIds)
{
    public static VideoSubjectsResponse From(VideoSubjects video) => new(video.VideoId, video.SubjectIds);
}
