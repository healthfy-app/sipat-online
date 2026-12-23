using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Endpoints.Subjects;

public sealed record VideoSubjectResponse(Guid Id, string Name)
{
    public static VideoSubjectResponse From(VideoSubject subject) => new(subject.Id, subject.Name);
}
