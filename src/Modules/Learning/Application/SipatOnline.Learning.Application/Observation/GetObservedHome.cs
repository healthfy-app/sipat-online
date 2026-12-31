using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Participation;

namespace SipatOnline.Learning.Application.Observation;

/// <summary>The home of the company's participants, as the operation sees it: every day of theirs, and nothing watched yet.</summary>
public sealed class GetObservedHome(ObservedCompany company, TimeProvider timeProvider) : IUseCase<ObservedHomeQuery, LearningHome>
{
    public Task<Result<LearningHome>> HandleAsync(ObservedHomeQuery query, CancellationToken cancellationToken) =>
        company.DaysAsync(cancellationToken).MapAsync(days =>
            LearningHome.Of(days.Select(day => LearningExperience.Of(day, OperationDoor.Instance)).ToArray(), timeProvider));
}
