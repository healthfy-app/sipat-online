namespace SipatOnline.Learning.Endpoints.Programs;

/// <param name="EndsOn">The limit date (the last day the training can be taken); read only when <paramref name="SetLimit"/> is true, so a caller that does not send it leaves the limit as it is.</param>
/// <param name="OpensByDay">The days open to the participants each on its own date; not said, it stays as it is.</param>
public sealed record SaveSipatPlanRequest(IReadOnlyList<ProgramDayDto>? Days, DateOnly? EndsOn = null, bool? SetLimit = null, bool? OpensByDay = null);
