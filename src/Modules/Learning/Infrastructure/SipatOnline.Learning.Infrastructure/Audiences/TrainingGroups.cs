using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Audiences;
using SipatOnline.Learning.Contracts;
using SipatOnline.Learning.Domain.Audiences;
using SipatOnline.Learning.Infrastructure.Reach;

namespace SipatOnline.Learning.Infrastructure.Audiences;

/// <summary>
/// The groups of the company, as the trainings name them, for a training being created. The same checks the audience screen
/// makes (<see cref="AudienceCheck"/>); which groups it gets is decided by the module that creates it.
/// </summary>
public sealed class TrainingGroups(TrainingReach trainings, ITrainingAudiences audiences, AudienceCheck check) : ITrainingGroups
{
    public IReadOnlyList<TrainingGroup> Tidy(IReadOnlyList<TrainingGroup> groups) => Groups(AudienceRules.Tidy(Targets(groups)));

    public Task<DomainError?> RefuseAsync(Guid companyId, IReadOnlyList<TrainingGroup> groups, CancellationToken cancellationToken) =>
        check.RefuseAsync(companyId, Targets(groups), TrainingAudience.Everyone, cancellationToken);

    public async Task<Result<IReadOnlyList<TrainingGroup>>> OfTrainingAsync(Guid companyId, Guid trainingId, CancellationToken cancellationToken)
    {
        var found = await trainings.FindAsync(companyId, trainingId, changes: false, cancellationToken);
        if (!found.IsSuccess) return found.Error;
        // as they are: a unit put away since stays in the copy as it does in the original
        var audience = (await audiences.OfAsync(companyId, [trainingId], cancellationToken))[trainingId];
        return Result<IReadOnlyList<TrainingGroup>>.Success(Groups(audience.Targets));
    }

    private static AudienceTarget[] Targets(IEnumerable<TrainingGroup> groups) =>
        groups.Select(group => new AudienceTarget(group.UnitId, group.SectorId)).ToArray();

    private static TrainingGroup[] Groups(IEnumerable<AudienceTarget> targets) =>
        targets.Select(target => new TrainingGroup(target.UnitId, target.SectorId)).ToArray();
}
