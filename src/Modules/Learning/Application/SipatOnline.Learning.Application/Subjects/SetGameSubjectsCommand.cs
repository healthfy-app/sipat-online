namespace SipatOnline.Learning.Application.Subjects;

public sealed record SetGameSubjectsCommand(Guid ModuleId, IReadOnlyList<Guid>? SubjectIds);
