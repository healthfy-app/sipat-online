using Microsoft.EntityFrameworkCore;
using Npgsql;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Learning;
using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Draws;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Learning.Infrastructure.Draws;

/// <summary>The draws in their tables: the draw, its urn, its picks and the photos of its prizes (<see cref="DrawRows"/>).</summary>
public sealed class EfDrawStore(PlatformDbContext db) : IDrawStore, IScheduledDrawStore
{
    // no row is held, so nobody watching or taking part waits: only another change to the draws of this training does
    public Task HoldTrainingAsync(Guid sipatEventId, CancellationToken cancellationToken) =>
        db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({$"sipat.draws:{sipatEventId:D}"}, 0))", cancellationToken);

    public async Task<PrizeDraw?> FindAsync(Guid tenantId, Guid drawId, CancellationToken cancellationToken) =>
        (await db.LoadDrawsAsync(db.PrizeDraws.AsNoTracking().OfCompany(tenantId).Where(draw => draw.Id == drawId), tenantId, cancellationToken)).SingleOrDefault();

    public Task<IReadOnlyList<PrizeDraw>> ListAsync(Guid tenantId, Guid sipatEventId, CancellationToken cancellationToken) =>
        db.LoadDrawsAsync(db.PrizeDraws.AsNoTracking().OfCompany(tenantId).Where(draw => draw.SipatEventId == sipatEventId), tenantId, cancellationToken);

    public async Task AddAsync(PrizeDraw draw, IReadOnlyList<DrawPhoto> photos, CancellationToken cancellationToken)
    {
        var row = DrawRows.New(draw);
        row.Choose(draw);
        row.PublishedAt = draw.PublishedAt;
        row.UrnCode = draw.UrnCode;
        db.PrizeDraws.Add(row);
        db.PrizeDrawEntries.AddRange(DrawRows.Entries(draw.TenantId, draw.Id, draw.Entries));
        db.PrizeDrawPhotos.AddRange(DrawRows.Photos(draw, photos));
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<DrawPhoto?> PhotoAsync(Guid tenantId, Guid drawId, int prize, CancellationToken cancellationToken) =>
        await db.PrizeDrawPhotos.AsNoTracking().OfCompany(tenantId).Where(photo => photo.DrawId == drawId && photo.Prize == prize)
            .Select(photo => new DrawPhoto(photo.Prize, photo.Data, photo.ContentType)).SingleOrDefaultAsync(cancellationToken);

    public async Task<bool> TryAddPickAsync(Guid tenantId, Guid drawId, DrawPick pick, CancellationToken cancellationToken)
    {
        var row = DrawRows.Pick(tenantId, drawId, pick);
        db.PrizeDrawPicks.Add(row);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // the place in the order was taken at the same moment: the first one stands (any other failure goes up to the log)
            db.Entry(row).State = EntityState.Detached;
            return false;
        }
        catch
        {
            db.Entry(row).State = EntityState.Detached;
            throw;
        }
    }

    public async Task<bool> TryEndAsync(Guid tenantId, Guid drawId, DrawStatus end, DateTimeOffset? publishedAt, CancellationToken cancellationToken) =>
        await db.PrizeDraws.OfCompany(tenantId).Where(draw => draw.Id == drawId && draw.Status == (int)DrawStatus.Running)
            .ExecuteUpdateAsync(set => set.SetProperty(draw => draw.Status, (int)end).SetProperty(draw => draw.PublishedAt, publishedAt), cancellationToken) == 1;

    public async Task<PrizeDraw?> HoldAsync(Guid tenantId, Guid drawId, CancellationToken cancellationToken)
    {
        var held = db.PrizeDraws.FromSqlInterpolated(
            $"""SELECT * FROM learning."PrizeDraws" WHERE "Id" = {drawId} AND "Status" = {(int)DrawStatus.Scheduled} FOR UPDATE""");
        return (await db.LoadDrawsAsync(held.AsNoTracking().OfCompany(tenantId), tenantId, cancellationToken)).SingleOrDefault();
    }

    public async Task SaveScheduledAsync(PrizeDraw draw, IReadOnlyList<DrawPhoto> photos, CancellationToken cancellationToken)
    {
        var row = await db.PrizeDraws.OfCompany(draw.TenantId).SingleOrDefaultAsync(item => item.Id == draw.Id, cancellationToken);
        if (row is null) db.PrizeDraws.Add(row = DrawRows.New(draw));
        row.Choose(draw);
        row.Status = (int)DrawStatus.Scheduled;
        // the urn is made when it runs
        row.UrnCode = string.Empty;
        row.DayId = draw.DayId;
        row.Time = draw.Time;
        await db.SaveChangesAsync(cancellationToken);
        await db.PrizeDrawPhotos.OfCompany(draw.TenantId).Where(photo => photo.DrawId == draw.Id).ExecuteDeleteAsync(cancellationToken);
        db.PrizeDrawPhotos.AddRange(DrawRows.Photos(draw, photos));
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> DeleteScheduledAsync(Guid tenantId, Guid drawId, CancellationToken cancellationToken)
    {
        var gone = await db.PrizeDraws.OfCompany(tenantId).Where(draw => draw.Id == drawId && draw.Status == (int)DrawStatus.Scheduled)
            .ExecuteDeleteAsync(cancellationToken);
        if (gone == 0) return false;
        await db.PrizeDrawPhotos.OfCompany(tenantId).Where(photo => photo.DrawId == drawId).ExecuteDeleteAsync(cancellationToken);
        return true;
    }

    // the platform's own work, with no company of its own: it reads the draws of every company (there is no request, so no filter)
    public Task<IReadOnlyList<PrizeDraw>> ScheduledAsync(CancellationToken cancellationToken) =>
        db.LoadDrawsAsync(db.PrizeDraws.AsNoTracking().Where(draw => draw.Status == (int)DrawStatus.Scheduled
            && db.Tenants.Any(tenant => tenant.Id == draw.TenantId && tenant.DrawEnabled)
            && db.SipatEvents.Any(training => training.Id == draw.SipatEventId && training.Status == SipatEventStatus.Published)), null, cancellationToken);

    public async Task PublishAsync(PrizeDraw drawn, CancellationToken cancellationToken)
    {
        db.PrizeDrawEntries.AddRange(DrawRows.Entries(drawn.TenantId, drawn.Id, drawn.Entries));
        db.PrizeDrawPicks.AddRange(drawn.Picks.Select(pick => DrawRows.Pick(drawn.TenantId, drawn.Id, pick)));
        await db.SaveChangesAsync(cancellationToken);
        await db.PrizeDraws.OfCompany(drawn.TenantId).Where(draw => draw.Id == drawn.Id).ExecuteUpdateAsync(set => set
            .SetProperty(draw => draw.Status, (int)drawn.Status)
            .SetProperty(draw => draw.PublishedAt, drawn.PublishedAt)
            .SetProperty(draw => draw.UrnCode, drawn.UrnCode), cancellationToken);
    }
}
