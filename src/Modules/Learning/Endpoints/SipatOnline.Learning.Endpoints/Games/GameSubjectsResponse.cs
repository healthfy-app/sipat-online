using SipatOnline.Learning.Application.Subjects;

namespace SipatOnline.Learning.Endpoints.Games;

public sealed record GameSubjectsResponse(Guid ModuleId, IReadOnlyList<Guid> SubjectIds)
{
    public static GameSubjectsResponse From(GameSubjects game) => new(game.ModuleId, game.SubjectIds);
}
