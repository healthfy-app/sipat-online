using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Activities;

namespace SipatOnline.Learning.Application.Activities;

/// <summary>The games of a day of the participant, with what they made of each.</summary>
public sealed class GetDayActivities(ParticipantActivities days) : IUseCase<DayActivitiesQuery, LearningActivities>
{
    public Task<Result<LearningActivities>> HandleAsync(DayActivitiesQuery query, CancellationToken cancellationToken) =>
        days.FindAsync(query.TrackId, cancellationToken).MapAsync(day => day.Activities);
}
