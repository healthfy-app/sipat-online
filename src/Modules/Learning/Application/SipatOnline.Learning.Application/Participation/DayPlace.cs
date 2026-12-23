namespace SipatOnline.Learning.Application.Participation;

/// <summary>Where a day is in its training, and when it is.</summary>
/// <param name="OpensOn">The date it opens on, in a training whose days open each on its own; null when it is open since it was delivered.</param>
public sealed record DayPlace(string? Title, int? Position, int? CoursePosition, DateOnly? Date, DateOnly? OpensOn);
