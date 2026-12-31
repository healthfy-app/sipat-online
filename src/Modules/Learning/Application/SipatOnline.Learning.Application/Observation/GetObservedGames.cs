using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Activities;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Domain.Activities;

namespace SipatOnline.Learning.Application.Observation;

/// <summary>The games of a day of the company's participants, none of them played. A company whose plan has no games has none here either.</summary>
public sealed class GetObservedGames(ObservedCompany company, IDeliveredGames delivered, IProgramPlan plan) : IUseCase<ObservedGamesQuery, LearningActivities>
{
    public async Task<Result<LearningActivities>> HandleAsync(ObservedGamesQuery query, CancellationToken cancellationToken)
    {
        var found = await company.OpenDayAsync(query.TrackId, cancellationToken);
        if (!found.IsSuccess) return found.Error;

        var day = found.Value;
        var games = await plan.HasGamesAsync(cancellationToken) ? await delivered.FindAsync(day, cancellationToken) : null;
        return Result<LearningActivities>.Success(new LearningActivities(day.RevisionId, games?.Unplayed(day) ?? []));
    }
}
