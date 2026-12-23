using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Learning.Audiences;
using SipatOnline.Infrastructure.Persistence.Sipats;
using SipatOnline.Learning.Contracts;
using SipatOnline.Sipats.Application.Sipats;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Sipats.Infrastructure.Persistence;

/// <summary>
/// The trainings of the company. One is changed while it is held (<see cref="HoldAsync"/>): an editor changing the title and
/// another publishing, at the same moment, each keep their change.
/// </summary>
public sealed class EfSipatEventStore(PlatformDbContext dbContext, ITrainingReach reach, ITrainingContents contents) : ISipatEventStore
{
    public Task AddAsync(SipatEvent sipatEvent, IReadOnlyList<SipatEventTarget> targets, CancellationToken cancellationToken)
    {
        var entity = ToEntity(sipatEvent);
        entity.CourseId = contents.Open(entity.TenantId, entity.Title, entity.CreatedAt);
        dbContext.SipatEvents.Add(entity);
        // who it is for goes in the same save as the training: there is no moment when it is everyone's
        dbContext.SipatEventTargets.AddRange(targets.Select(target => new SipatEventTargetEntity
        {
            Id = Guid.NewGuid(),
            SipatEventId = entity.Id,
            TenantId = entity.TenantId,
            UnitId = target.UnitId,
            SectorId = target.SectorId
        }));
        return Task.CompletedTask;
    }

    public async Task<SipatEvent?> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        if (await reach.SeenAsync(cancellationToken) is { } seen && !seen.Contains(id)) return null;
        // the company filter keeps it to the company of the request
        var entity = await dbContext.SipatEvents.AsNoTracking().SingleOrDefaultAsync(sipatEvent => sipatEvent.Id == id, cancellationToken);
        return entity is null ? null : ToDomain(entity);
    }

    // its key stays as it is, so what other tables write about the training does not wait
    public Task HoldAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"""SELECT 1 FROM sipats."SipatEvents" WHERE "Id" = {id} FOR NO KEY UPDATE""", cancellationToken);

    public async Task<Result<Done>> CheckOwnedAsync(TenantId tenantId, Guid id, CancellationToken cancellationToken) =>
        await reach.RefuseNotTheirsAsync(tenantId.Value, id, cancellationToken) is { } refused ? refused : Done.Success;

    public async Task<SipatEventPage> ListAsync(int offset, int limit, CancellationToken cancellationToken)
    {
        // the company filter keeps it to the company of the request
        var tenantEvents = dbContext.SipatEvents.AsNoTracking();
        if (await reach.SeenAsync(cancellationToken) is { } seen)
        {
            var ids = seen.ToArray();
            tenantEvents = tenantEvents.Where(sipatEvent => ids.Contains(sipatEvent.Id));
        }

        var totalCount = await tenantEvents.CountAsync(cancellationToken);
        var entities = await tenantEvents
            .OrderBy(sipatEvent => sipatEvent.StartsAt)
            .ThenBy(sipatEvent => sipatEvent.Id)
            .Skip(offset)
            .Take(limit)
            .ToListAsync(cancellationToken);
        return new SipatEventPage(
            entities.Select(ToDomain).ToArray(),
            offset,
            limit,
            totalCount);
    }

    public async Task SaveAsync(SipatEvent sipatEvent, CancellationToken cancellationToken)
    {
        var entity = await dbContext.SipatEvents.SingleAsync(existing => existing.Id == sipatEvent.Id, cancellationToken);
        // what this request had already read of it may be from before it was held
        await dbContext.Entry(entity).ReloadAsync(cancellationToken);
        var renamed = entity.Title != sipatEvent.Title.Value;
        entity.Title = sipatEvent.Title.Value;
        entity.Description = sipatEvent.Description;
        entity.StartsAt = sipatEvent.StartsAt;
        entity.EndsAt = sipatEvent.EndsAt;
        entity.Status = sipatEvent.Status;
        if (renamed) await contents.RenameAsync(entity.CourseId, entity.Title, cancellationToken);
        // written now: whoever reads the training next, in this same transaction, reads it as it is
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static SipatEventEntity ToEntity(SipatEvent sipatEvent) =>
        new()
        {
            Id = sipatEvent.Id,
            TenantId = sipatEvent.TenantId.Value,
            Title = sipatEvent.Title.Value,
            Description = sipatEvent.Description,
            StartsAt = sipatEvent.StartsAt,
            EndsAt = sipatEvent.EndsAt,
            CreatedAt = sipatEvent.CreatedAt,
            Status = sipatEvent.Status
        };

    private static SipatEvent ToDomain(SipatEventEntity entity)
    {
        var result = SipatEvent.Reconstitute(
            entity.Id,
            new TenantId(entity.TenantId),
            entity.Title,
            entity.Description,
            entity.StartsAt,
            entity.EndsAt,
            entity.CreatedAt,
            entity.Status);
        if (!result.IsSuccess)
        {
            throw new InvalidOperationException(
                $"SIPAT event {entity.Id:D} has invalid persisted data: {result.Error.Code}.");
        }

        return result.Value;
    }
}
