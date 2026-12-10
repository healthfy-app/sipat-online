namespace SipatOnline.Learning.Application.Programs;

public sealed record DatedReadyTrainingQuery(Guid CourseId, DateOnly StartsOn, bool WeekdaysOnly);
