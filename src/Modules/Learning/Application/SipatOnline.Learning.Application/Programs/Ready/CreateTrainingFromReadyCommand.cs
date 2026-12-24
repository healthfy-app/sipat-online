namespace SipatOnline.Learning.Application.Programs.Ready;

/// <summary>
/// A training of the operation taken whole by the company, starting on <paramref name="StartsOn"/>; its days skip the
/// weekend when <paramref name="WeekdaysOnly"/>. <paramref name="EndsOn"/> and <paramref name="OpensByDay"/>, not said,
/// are as the operation made it.
/// </summary>
public sealed record CreateTrainingFromReadyCommand(Guid CourseId, DateOnly StartsOn, bool WeekdaysOnly, DateOnly? EndsOn, bool? OpensByDay);
