using SipatOnline.Learning.Application.Activities;

namespace SipatOnline.Learning.Endpoints.Activities;

public sealed record DayActivitiesResponse(Guid RevisionId, IReadOnlyList<DayActivityResponse> Items)
{
    public static DayActivitiesResponse From(LearningActivities activities) =>
        new(activities.RevisionId, [.. activities.Items.Select(DayActivityResponse.From)]);
}
