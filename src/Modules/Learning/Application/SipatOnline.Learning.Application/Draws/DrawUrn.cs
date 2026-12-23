using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Reach;
using SipatOnline.Learning.Application.Reports;

namespace SipatOnline.Learning.Application.Draws;

/// <summary>
/// Who could go into the urn of a training: the active people it was given to, within reach, with their days. A draw held
/// on a day counts only the days up to it (<c>upToDay</c>, from 1): on day 2, who finished days 1 and 2 finished it all.
/// </summary>
public sealed class DrawUrn(IReachedTrainings reached, IParticipationReads participation, IDrawDirectory directory)
{
    public async Task<Result<IReadOnlyList<DrawCandidate>>> CandidatesAsync(
        DrawManager manager, Guid sipatEventId, PeopleScope scope, CancellationToken cancellationToken, int? upToDay = null)
    {
        var tenantId = manager.Company.Value;
        var trainings = await directory.TrainingsAsync(tenantId, cancellationToken);
        var visible = await reached.VisibleIdsAsync(tenantId, cancellationToken);
        if (!trainings.Any(training => training.Id == sipatEventId) || (visible is not null && !visible.Contains(sipatEventId)))
        {
            return DrawErrors.TrainingNotFound;
        }

        return Result<IReadOnlyList<DrawCandidate>>.Success(await OfAsync(manager.Company, sipatEventId, manager.Reach.Narrow(scope), upToDay, cancellationToken));
    }

    /// <summary>The candidates of a published training of the company, for the platform drawing a draw set ahead (no one asking).</summary>
    public async Task<IReadOnlyList<DrawCandidate>> OfAsync(TenantId company, Guid sipatEventId, PeopleScope scope, int? upToDay, CancellationToken cancellationToken)
    {
        // only the rows of this training leave the database, not the whole company's
        var rows = await participation.OfTrainingAsync(company, sipatEventId, scope, cancellationToken);
        var days = rows.Where(row => row.SipatEventId == sipatEventId && (upToDay is null || row.DayPosition is null || row.DayPosition <= upToDay))
            .GroupBy(row => row.ParticipantId)
            .ToDictionary(group => group.Key, group => (Done: group.Count(row => row.IsCompleted), Total: group.Count()));
        var people = await directory.PeopleAsync(company.Value, days.Keys.ToArray(), cancellationToken);
        return people.Values
            .Select(person => new DrawCandidate(person, days[person.PersonId].Done, days[person.PersonId].Total))
            .OrderBy(candidate => candidate.Person.Name, StringComparer.CurrentCulture)
            .ToArray();
    }
}
