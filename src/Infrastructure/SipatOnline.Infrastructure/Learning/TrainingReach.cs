using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Sipats;
using SipatOnline.Learning.Application;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Infrastructure.Learning;

/// <summary>
/// Which trainings of the company whoever asks reaches. A coordinator changes the ones that are only of their units, at
/// any moment of them; the ones that also reach others (the whole company, several units, a sector of every unit) they
/// see once those are out, and do not change. Who says whose a training is, is its audience now, never who made it.
/// </summary>
public sealed class TrainingReach(PlatformDbContext db, ICompanyReach companyReach, TrainingWindow window)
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
    public async Task<IReadOnlySet<Guid>?> VisibleIdsAsync(Guid tenant, CancellationToken token) =>
        (await companyReach.CurrentAsync(token)).WholeCompany ? null
            : (await (await VisibleAsync(db.SipatEvents.AsNoTracking().OfCompany(tenant), token))
                .Select(training => training.Id).ToListAsync(token)).ToHashSet();

    /// <summary>The training, tracked, when they see it (and, to change it, when it is theirs).</summary>
    public async Task<Result<SipatEventEntity>> FindAsync(Guid tenant, Guid trainingId, bool changes, CancellationToken token)
    {
        var visible = await VisibleAsync(db.SipatEvents.OfCompany(tenant), token);
        var training = await visible.SingleOrDefaultAsync(item => item.Id == trainingId, token);
        if (training is null) return Result<SipatEventEntity>.Failure(NotFound);
        return !changes || await OwnsAsync(tenant, trainingId, token)
            ? Result<SipatEventEntity>.Success(training)
            : Result<SipatEventEntity>.Failure(NotTheirs);
    }

    /// <summary>The training, tracked, to change: theirs, and not ended (<see cref="TrainingWindow"/>).</summary>
    public async Task<Result<SipatEventEntity>> FindToChangeAsync(Guid tenant, Guid trainingId, CancellationToken token)
    {
        var found = await FindAsync(tenant, trainingId, changes: true, token);
        if (!found.IsSuccess) return found;
        return await window.RefuseChangeAsync(found.Value.EndsAt, token) is { } ended
            ? Result<SipatEventEntity>.Failure(ended)
            : found;
    }

    /// <summary>Whether it is theirs to change.</summary>
    public async Task<bool> OwnsAsync(Guid tenant, Guid trainingId, CancellationToken token)
    {
        var reach = await companyReach.CurrentAsync(token);
        return reach.WholeCompany || reach.Owns((await TrainingAudienceService.OfAsync(db, tenant, [trainingId], token))[trainingId]);
    }

    public static DomainError NotFound { get; } = new("sipat.not_found", "O treinamento não foi encontrado.", ErrorKind.NotFound);

    public static DomainError NotTheirs { get; } =
        new("sipat.forbidden", "Este treinamento também é de outras unidades: quem o altera é o administrador da empresa.", ErrorKind.Forbidden);
}

