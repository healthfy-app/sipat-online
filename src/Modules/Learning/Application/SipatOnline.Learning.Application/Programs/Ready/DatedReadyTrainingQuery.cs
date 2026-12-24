namespace SipatOnline.Learning.Application.Programs.Ready;

public sealed record DatedReadyTrainingQuery(Guid CourseId, DateOnly StartsOn, bool WeekdaysOnly);
