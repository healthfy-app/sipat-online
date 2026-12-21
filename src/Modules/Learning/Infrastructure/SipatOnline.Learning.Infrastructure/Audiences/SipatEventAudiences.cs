using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Learning;
using SipatOnline.Learning.Application;
using SipatOnline.Sipats.Application.Sipats;

namespace SipatOnline.Learning.Infrastructure.Audiences;

/// <summary>
/// The groups of the company, as the trainings name them, read for the training being created. The same checks the
/// audience screen makes (<see cref="TrainingAudienceService"/>); the decision of which groups it gets is the use case's.
/// </summary>
public sealed class SipatEventAudiences(PlatformDbContext db, TrainingReach trainings) : ISipatEventAudiences
{
    public IReadOnlyList<SipatEventTarget> Tidy(IReadOnlyList<SipatEventTarget> targets) =>
        Targets(TrainingAudienceService.Tidy(Audience(targets)));

    public Task<DomainError?> RefuseAsync(TenantId company, IReadOnlyList<SipatEventTarget> targets, CancellationToken cancellationToken) =>
        TrainingAudienceService.CheckAsync(db, company.Value, Audience(targets), TrainingAudience.Everyone, cancellationToken);

    public async Task<Result<IReadOnlyList<SipatEventTarget>>> OfTrainingAsync(TenantId company, Guid trainingId, CancellationToken cancellationToken)
    {
        var found = await trainings.FindAsync(company.Value, trainingId, changes: false, cancellationToken);
        if (!found.IsSuccess) return found.Error;
        // as they are: a unit put away since stays in the copy as it does in the original
        var audience = (await TrainingAudienceService.OfAsync(db, company.Value, [trainingId], cancellationToken))[trainingId];
        return Result<IReadOnlyList<SipatEventTarget>>.Success(Targets(audience.Targets));
    }

    // the company filter keeps the units to the company of the request
    public Task<bool> CompanyHasUnitsAsync(CancellationToken cancellationToken) =>
        db.CompanyUnits.AnyAsync(unit => unit.IsActive, cancellationToken);

    private static AudienceTarget[] Audience(IEnumerable<SipatEventTarget> targets) =>
        targets.Select(target => new AudienceTarget(target.UnitId, target.SectorId)).ToArray();

    private static SipatEventTarget[] Targets(IEnumerable<AudienceTarget> targets) =>
        targets.Select(target => new SipatEventTarget(target.UnitId, target.SectorId)).ToArray();
}
