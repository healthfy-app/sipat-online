namespace SipatOnline.Learning.Endpoints.Programs;

/// <param name="WeekdaysOnly">The days skip Saturday and Sunday; true when it is not said.</param>
/// <param name="OpensByDay">The days open to the participants each on its own date; not said, as the operation made the training.</param>
public sealed record TakeReadyTrainingRequest(Guid CourseId, DateOnly StartsOn, DateOnly? EndsOn = null, bool? WeekdaysOnly = null, bool? OpensByDay = null);
