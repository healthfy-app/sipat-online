using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Learning.Contracts;
using SipatOnline.Sipats.Application.Sipats;

namespace SipatOnline.Sipats.Infrastructure.Adapters;

/// <summary>The groups a training can be for, as Learning, which keeps them, reads and checks them.</summary>
public sealed class SipatEventAudiences(PlatformDbContext db, ITrainingGroups groups) : ISipatEventAudiences
{
    public IReadOnlyList<SipatEventTarget> Tidy(IReadOnlyList<SipatEventTarget> targets) => Targets(groups.Tidy(Groups(targets)));

    public Task<DomainError?> RefuseAsync(TenantId company, IReadOnlyList<SipatEventTarget> targets, CancellationToken cancellationToken) =>
        groups.RefuseAsync(company.Value, Groups(targets), cancellationToken);

    public async Task<Result<IReadOnlyList<SipatEventTarget>>> OfTrainingAsync(TenantId company, Guid trainingId, CancellationToken cancellationToken) =>
        (await groups.OfTrainingAsync(company.Value, trainingId, cancellationToken)).Map(Targets);

    // the company filter keeps the units to the company of the request
    public Task<bool> CompanyHasUnitsAsync(CancellationToken cancellationToken) =>
        db.CompanyUnits.AnyAsync(unit => unit.IsActive, cancellationToken);

    private static TrainingGroup[] Groups(IEnumerable<SipatEventTarget> targets) =>
        targets.Select(target => new TrainingGroup(target.UnitId, target.SectorId)).ToArray();

    private static IReadOnlyList<SipatEventTarget> Targets(IEnumerable<TrainingGroup> groups) =>
        groups.Select(group => new SipatEventTarget(group.UnitId, group.SectorId)).ToArray();
}
