using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Persistence.Sipats;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Contracts;
using SipatOnline.Learning.Domain.Audiences;
using SipatOnline.Learning.Domain.CompanyTrainings;
using SipatOnline.Learning.Infrastructure.Audiences;
using SipatOnline.Sipats.Contracts;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Learning.Infrastructure.Reach;

/// <summary>
/// Which trainings of the company whoever asks reaches. A coordinator changes the ones that are only of their units, at
/// any moment of them; the ones that also reach others (the whole company, several units, a sector of every unit) they
/// see once those are out, and do not change. Who says whose a training is, is its audience now, never who made it.
/// </summary>
public sealed class TrainingReach(PlatformDbContext db, ICompanyReach companyReach, ITrainingWindow window) : ITrainingReach
{
    /// <summary>Only the trainings they see.</summary>
    public async Task<IQueryable<SipatEventEntity>> VisibleAsync(IQueryable<SipatEventEntity> trainings, CancellationToken token)
    {
        var reach = await companyReach.CurrentAsync(token);
        if (reach.Units is not { } reached) return trainings;
        var units = reached.ToArray();
        return trainings.Where(training => units.Length > 0 && (
            // only of their units: theirs, whatever its stage
            (db.SipatEventTargets.Any(target => target.SipatEventId == training.Id) &&
                !db.SipatEventTargets.Any(target => target.SipatEventId == training.Id && (target.UnitId == null || !units.Contains(target.UnitId.Value)))) ||
            // and the company's that reach them, once they are out; a draft of it is nobody's but the administrator's
            ((training.Status == SipatEventStatus.Published || db.LearningTracks.Any(track => track.SipatEventId == training.Id)) &&
                (!db.SipatEventTargets.Any(target => target.SipatEventId == training.Id) ||
                    db.SipatEventTargets.Any(target => target.SipatEventId == training.Id && (target.UnitId == null || units.Contains(target.UnitId.Value)))))));
    }

    /// <summary>The trainings of the company they see; null is every one of them.</summary>
    public Task<IReadOnlySet<Guid>?> VisibleIdsAsync(Guid tenant, CancellationToken token) =>
        IdsAsync(db.SipatEvents.AsNoTracking().OfCompany(tenant), token);

    // the company filter keeps it to the company of the request
    public Task<IReadOnlySet<Guid>?> SeenAsync(CancellationToken cancellationToken) => IdsAsync(db.SipatEvents.AsNoTracking(), cancellationToken);

    /// <summary>The training, when they see it (and, to change it, when it is theirs).</summary>
    public async Task<Result<SipatEventEntity>> FindAsync(Guid tenant, Guid trainingId, bool changes, CancellationToken token)
    {
        var visible = await VisibleAsync(db.SipatEvents.AsNoTracking().OfCompany(tenant), token);
        var training = await visible.SingleOrDefaultAsync(item => item.Id == trainingId, token);
        if (training is null) return ProgramErrors.NotFound;
        return !changes || await OwnsAsync(tenant, trainingId, token)
            ? Result<SipatEventEntity>.Success(training)
            : CompanyTrainingErrors.NotTheirs;
    }

    /// <summary>The training, to change: theirs, and not ended (<see cref="ITrainingWindow"/>).</summary>
    public async Task<Result<SipatEventEntity>> FindToChangeAsync(Guid tenant, Guid trainingId, CancellationToken token)
    {
        var found = await FindAsync(tenant, trainingId, changes: true, token);
        if (!found.IsSuccess) return found;
        return await window.RefuseFrozenAsync(found.Value.EndsAt, token) is { } ended ? ended : found;
    }

    /// <summary>Whether it is theirs to change.</summary>
    public Task<bool> OwnsAsync(Guid tenant, Guid trainingId, CancellationToken token) => OwnsAllAsync(tenant, [trainingId], token);

    /// <summary>Whether every one of them is theirs to change; none is.</summary>
    public async Task<bool> OwnsAllAsync(Guid tenant, IReadOnlyCollection<Guid> trainingIds, CancellationToken token)
    {
        if (trainingIds.Count == 0) return true;
        var reach = await companyReach.CurrentAsync(token);
        return reach.WholeCompany || (await EfTrainingAudiences.OfAsync(db, tenant, trainingIds, token)).Values.All(reach.Owns);
    }

    public async Task<DomainError?> RefuseNotTheirsAsync(Guid companyId, Guid trainingId, CancellationToken cancellationToken) =>
        await OwnsAsync(companyId, trainingId, cancellationToken) ? null : CompanyTrainingErrors.NotTheirs;

    private async Task<IReadOnlySet<Guid>?> IdsAsync(IQueryable<SipatEventEntity> trainings, CancellationToken token) =>
        (await companyReach.CurrentAsync(token)).WholeCompany ? null
            : (await (await VisibleAsync(trainings, token)).Select(training => training.Id).ToListAsync(token)).ToHashSet();
}
