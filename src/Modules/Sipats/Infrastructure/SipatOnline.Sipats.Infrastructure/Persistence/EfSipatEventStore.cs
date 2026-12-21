using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Learning;
using SipatOnline.Infrastructure.Sipats;
using SipatOnline.Sipats.Application.Sipats;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Sipats.Infrastructure.Persistence;

/// <summary>
/// The trainings of the company. A save writes only what the request changed from the training it was given: an editor
/// changing the title and another publishing, at the same moment, each keep their change.
/// </summary>
public sealed class EfSipatEventStore(PlatformDbContext dbContext, TrainingReach trainings) : ISipatEventStore
{
    // what was handed out, as it was: the training itself is changed in place by the use case before it comes back
    private readonly Dictionary<Guid, Fields> given = [];

    private sealed record Fields(string Title, string? Description, DateTimeOffset StartsAt, DateTimeOffset EndsAt, SipatEventStatus Status)
    {
        public static Fields Of(SipatEvent item) => new(item.Title.Value, item.Description, item.StartsAt, item.EndsAt, item.Status);
    }

    public Task AddAsync(SipatEvent sipatEvent, IReadOnlyList<SipatEventTarget> targets, CancellationToken cancellationToken)
    {
        // a training is born with its content: a training of its own, the company's, where its days (Títulos), videos and cover live
        var course = new PlatformCourseEntity
        {
            Id = Guid.NewGuid(),
            Title = sipatEvent.Title.Value,
            CreatedAt = sipatEvent.CreatedAt,
            TenantId = sipatEvent.TenantId.Value,
        };
        dbContext.PlatformCourses.Add(course);
        var entity = ToEntity(sipatEvent);
        entity.CourseId = course.Id;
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
        // the company filter keeps it to the company of the request
        var visible = await trainings.VisibleAsync(dbContext.SipatEvents.AsNoTracking(), cancellationToken);
        var entity = await visible.SingleOrDefaultAsync(sipatEvent => sipatEvent.Id == id, cancellationToken);
        if (entity is null) return null;
        var found = ToDomain(entity);
        given[found.Id] = Fields.Of(found);
        return found;
    }

    public async Task<Result<Done>> CheckOwnedAsync(TenantId tenantId, Guid id, CancellationToken cancellationToken) =>
        await trainings.OwnsAsync(tenantId.Value, id, cancellationToken) ? Done.Success : TrainingReach.NotTheirs;

    public async Task<SipatEventPage> ListAsync(int offset, int limit, CancellationToken cancellationToken)
    {
        // the company filter keeps it to the company of the request
        var tenantEvents = await trainings.VisibleAsync(dbContext.SipatEvents.AsNoTracking(), cancellationToken);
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
        var entity = await dbContext.SipatEvents.SingleOrDefaultAsync(existing => existing.Id == sipatEvent.Id, cancellationToken);
        if (entity is null)
        {
            throw new InvalidOperationException(
                $"SIPAT event {sipatEvent.Id:D} was not found in tenant {sipatEvent.TenantId.Value:D}.");
        }

        var before = given.GetValueOrDefault(sipatEvent.Id);
        var after = Fields.Of(sipatEvent);
        bool Changed<T>(Func<Fields, T> field) => before is null || !EqualityComparer<T>.Default.Equals(field(before), field(after));
        if (Changed(item => item.Description)) entity.Description = sipatEvent.Description;
        if (Changed(item => item.StartsAt)) entity.StartsAt = sipatEvent.StartsAt;
        if (Changed(item => item.EndsAt)) entity.EndsAt = sipatEvent.EndsAt;
        if (Changed(item => item.Status)) entity.Status = sipatEvent.Status;
        given[sipatEvent.Id] = after;
        if (!Changed(item => item.Title)) return;

        entity.Title = sipatEvent.Title.Value;
        // one name: the training's content carries it too
        var course = await dbContext.PlatformCourses.SingleOrDefaultAsync(item => item.Id == entity.CourseId, cancellationToken);
        if (course is not null) course.Title = entity.Title;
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
