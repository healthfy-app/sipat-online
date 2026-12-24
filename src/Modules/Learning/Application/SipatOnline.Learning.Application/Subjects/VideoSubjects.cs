namespace SipatOnline.Learning.Application.Subjects;

/// <summary>The assuntos a video is in.</summary>
public sealed record VideoSubjects(Guid VideoId, IReadOnlyList<Guid> SubjectIds);
