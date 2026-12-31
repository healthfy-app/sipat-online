using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Participation;

namespace SipatOnline.Learning.Application.Observation;

/// <summary>A day of the company's participants with its videos, as the operation sees it.</summary>
public sealed class GetObservedDay(ObservedCompany company, TimeProvider timeProvider) : IUseCase<ObservedDayQuery, LearningExperience>
{
    public Task<Result<LearningExperience>> HandleAsync(ObservedDayQuery query, CancellationToken cancellationToken) =>
        company.DayAsync(query.TrackId, cancellationToken)
            .MapAsync(day => DayTelling.Told(LearningExperience.Of(day, OperationDoor.Instance), timeProvider));
}
