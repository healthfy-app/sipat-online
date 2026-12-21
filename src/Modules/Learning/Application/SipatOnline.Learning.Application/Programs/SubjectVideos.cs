using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Programs;

/// <summary>An assunto of the operation (of no company) as the plan rules read it: whether it is published and its videos.</summary>
public sealed record SubjectVideos(Guid CourseId, PlatformCourseStatus Status, IReadOnlyList<Guid> VideoIds);
