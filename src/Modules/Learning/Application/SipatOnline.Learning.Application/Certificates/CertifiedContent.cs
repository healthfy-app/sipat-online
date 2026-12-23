namespace SipatOnline.Learning.Application.Certificates;

/// <summary>A content of a training (a day, a course) as it was given to a participant.</summary>
/// <param name="RevisionId">Its current version; null when nothing of it was published.</param>
public sealed record CertifiedContent(
    Guid TrackId, Guid TrainingId, Guid? RevisionId, string Title, int? DayPosition, DateOnly? DayDate, int? CoursePosition);
