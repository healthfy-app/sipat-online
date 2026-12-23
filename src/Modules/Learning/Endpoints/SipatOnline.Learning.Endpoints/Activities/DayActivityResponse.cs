using SipatOnline.Learning.Application.Activities;

namespace SipatOnline.Learning.Endpoints.Activities;

public sealed record DayActivityResponse(string Id, int AfterVideoCount, Guid? LessonId, long? TimeMilliseconds, string? Outcome,
    ActivityGameResponse Module)
{
    public static DayActivityResponse From(LearningActivity activity) => new(activity.Id, activity.AfterVideoCount, activity.LessonId,
        activity.TimeMilliseconds, activity.Outcome, ActivityGameResponse.From(activity.Module));
}
