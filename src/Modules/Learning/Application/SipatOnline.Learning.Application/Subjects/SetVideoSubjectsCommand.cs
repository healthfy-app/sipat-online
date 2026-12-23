namespace SipatOnline.Learning.Application.Subjects;

public sealed record SetVideoSubjectsCommand(Guid VideoId, IReadOnlyList<Guid>? SubjectIds);
