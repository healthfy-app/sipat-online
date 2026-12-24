using SipatOnline.Learning.Domain.Audiences;

namespace SipatOnline.Learning.Application.Programs.Weeks;

/// <summary>A training as its card shows it: how much it has, how long it runs, and its cover (the version changes with the photo).</summary>
/// <param name="OpensByDay">Its days open to the participants each on its own date.</param>
/// <param name="Own">Whoever asks may change it. The others they only see: the company's, for a coordinator.</param>
public sealed record SipatPlanSummary(Guid SipatEventId, int Days, int Videos, Guid CourseId, long DurationMilliseconds, long? CoverVersion,
    IReadOnlyList<AudienceTarget> Targets, bool OpensByDay = false, bool Own = true);
