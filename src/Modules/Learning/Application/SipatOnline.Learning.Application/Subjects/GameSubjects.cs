namespace SipatOnline.Learning.Application.Subjects;

/// <summary>The assuntos a game is in.</summary>
public sealed record GameSubjects(Guid ModuleId, IReadOnlyList<Guid> SubjectIds);
