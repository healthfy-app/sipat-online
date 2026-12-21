namespace SipatOnline.Learning.Application.Distribution;

public sealed record DistributionCourse(Guid TrackId, Guid? SourceCourseId, string Title, Guid SipatEventId);
