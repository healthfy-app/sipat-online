using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Draws;

/// <summary>Who could go into the urn of a training: the active people it was given to, within reach, with their days.</summary>
public sealed class DrawUrn(ILearningStore learningStore, IDrawDirectory directory)
{
    public async Task<Result<IReadOnlyList<DrawCandidate>>> CandidatesAsync(
        DrawManager manager, Guid sipatEventId, PeopleScope scope, CancellationToken cancellationToken)
    {
        var tenantId = manager.Company.Value;
        var trainings = await directory.TrainingsAsync(tenantId, cancellationToken);
        var visible = await learningStore.VisibleTrainingsAsync(manager.Company, cancellationToken);
        if (!trainings.Any(training => training.Id == sipatEventId) || (visible is not null && !visible.Contains(sipatEventId)))
        {
            return Result<IReadOnlyList<DrawCandidate>>.Failure(DrawErrors.TrainingNotFound);
        }

        var rows = await learningStore.ListParticipantProgressAsync(manager.Company, manager.Reach.Narrow(scope), cancellationToken);
        var days = rows.Where(row => row.SipatEventId == sipatEventId)
            .GroupBy(row => row.ParticipantId)
            .ToDictionary(group => group.Key, group => (Done: group.Count(row => row.IsCompleted), Total: group.Count()));
        var people = await directory.PeopleAsync(tenantId, days.Keys.ToArray(), cancellationToken);
        IReadOnlyList<DrawCandidate> candidates = people.Values
            .Select(person => new DrawCandidate(person, days[person.PersonId].Done, days[person.PersonId].Total))
            .OrderBy(candidate => candidate.Person.Name, StringComparer.CurrentCulture)
            .ToArray();
        return Result<IReadOnlyList<DrawCandidate>>.Success(candidates);
    }
}
