using Microsoft.EntityFrameworkCore;
using Npgsql;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Learning;
using SipatOnline.Infrastructure.Learning.Draws;
using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Draws;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Learning.Infrastructure.Draws;

/// <summary>The draws in their three tables: the draw, its urn and its picks (<see cref="DrawRows"/>).</summary>
public sealed class EfDrawStore(PlatformDbContext db) : IDrawStore, IScheduledDrawStore
{
    public async Task<PrizeDraw?> FindAsync(Guid tenantId, Guid drawId, CancellationToken cancellationToken) =>
        (await LoadAsync(db.PrizeDraws.AsNoTracking().OfCompany(tenantId).Where(draw => draw.Id == drawId), tenantId, cancellationToken)).SingleOrDefault();

    public Task<IReadOnlyList<PrizeDraw>> ListAsync(Guid tenantId, Guid? sipatEventId, CancellationToken cancellationToken)
    {
        var draws = db.PrizeDraws.AsNoTracking().OfCompany(tenantId);
        if (sipatEventId is { } training) draws = draws.Where(draw => draw.SipatEventId == training);
        return LoadAsync(draws, tenantId, cancellationToken);
    }

    public async Task<IReadOnlyList<DrawOutline>> OutlinesAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var draws = await LoadAsync(db.PrizeDraws.AsNoTracking().OfCompany(tenantId), tenantId, cancellationToken, onlyDrawn: true);
        if (draws.Count == 0) return [];
        var ids = draws.Select(draw => draw.Id).ToArray();
        // how many are in each urn, counted in the database: the urns themselves stay there
        var people = await db.PrizeDrawEntries.AsNoTracking().OfCompany(tenantId).Where(entry => ids.Contains(entry.DrawId))
            .GroupBy(entry => entry.DrawId).Select(group => new { group.Key, Count = group.Count() })
            .ToDictionaryAsync(item => item.Key, item => item.Count, cancellationToken);
        return draws.Select(draw => new DrawOutline(draw, people.GetValueOrDefault(draw.Id))).ToArray();
    }

    public async Task<IReadOnlyDictionary<Guid, DrawEntry>> EntriesOfAsync(Guid tenantId, Guid personId, CancellationToken cancellationToken) =>
        await db.PrizeDrawEntries.AsNoTracking().OfCompany(tenantId).Where(entry => entry.ParticipantId == personId)
            .ToDictionaryAsync(entry => entry.DrawId, DrawRows.Read, cancellationToken);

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

    public Task SetStatusAsync(Guid tenantId, Guid drawId, DrawStatus status, DateTimeOffset? publishedAt, CancellationToken cancellationToken) =>
        db.PrizeDraws.OfCompany(tenantId).Where(draw => draw.Id == drawId)
            .ExecuteUpdateAsync(set => set.SetProperty(draw => draw.Status, (int)status).SetProperty(draw => draw.PublishedAt, publishedAt), cancellationToken);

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

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await db.PrizeDrawPhotos.OfCompany(draw.TenantId).Where(photo => photo.DrawId == draw.Id).ExecuteDeleteAsync(cancellationToken);
        db.PrizeDrawPhotos.AddRange(DrawRows.Photos(draw, photos));
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<bool> DeleteScheduledAsync(Guid tenantId, Guid drawId, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var gone = await db.PrizeDraws.OfCompany(tenantId).Where(draw => draw.Id == drawId && draw.Status == (int)DrawStatus.Scheduled)
            .ExecuteDeleteAsync(cancellationToken);
        if (gone == 0) return false;
        await db.PrizeDrawPhotos.OfCompany(tenantId).Where(photo => photo.DrawId == drawId).ExecuteDeleteAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    // the platform's own work, with no company of its own: it reads the draws of every company (there is no request, so no filter)
    public Task<IReadOnlyList<PrizeDraw>> ScheduledAsync(CancellationToken cancellationToken) =>
        LoadAsync(db.PrizeDraws.AsNoTracking().Where(draw => draw.Status == (int)DrawStatus.Scheduled
            && db.Tenants.Any(tenant => tenant.Id == draw.TenantId && tenant.DrawEnabled)
            && db.SipatEvents.Any(training => training.Id == draw.SipatEventId && training.Status == SipatEventStatus.Published)), null, cancellationToken);

    public async Task<bool> TryStartScheduledAsync(Guid tenantId, Guid drawId, CancellationToken cancellationToken) =>
        await db.PrizeDraws.OfCompany(tenantId).Where(draw => draw.Id == drawId && draw.Status == (int)DrawStatus.Scheduled)
            .ExecuteUpdateAsync(set => set.SetProperty(draw => draw.Status, (int)DrawStatus.Running), cancellationToken) == 1;

    public async Task FixUrnAsync(Guid tenantId, Guid drawId, IReadOnlyList<DrawEntry> entries, string urnCode, CancellationToken cancellationToken)
    {
        db.PrizeDrawEntries.AddRange(DrawRows.Entries(tenantId, drawId, entries));
        // a failed urn leaves nothing behind for the next draw of the turn to send again
        try { await db.SaveChangesAsync(cancellationToken); }
        catch { db.ChangeTracker.Clear(); throw; }
        await db.PrizeDraws.OfCompany(tenantId).Where(draw => draw.Id == drawId)
            .ExecuteUpdateAsync(set => set.SetProperty(draw => draw.UrnCode, urnCode), cancellationToken);
    }

    /// <param name="onlyDrawn">Reads, of each urn, only the entries of the people drawn (see <see cref="DrawOutline"/>).</param>
    private async Task<IReadOnlyList<PrizeDraw>> LoadAsync(IQueryable<PrizeDrawEntity> query, Guid? tenantId, CancellationToken cancellationToken, bool onlyDrawn = false)
    {
        var draws = await query.OrderByDescending(draw => draw.CreatedAt).ToListAsync(cancellationToken);
        if (draws.Count == 0) return [];
        var ids = draws.Select(draw => draw.Id).ToArray();
        var entryRows = Of(db.PrizeDrawEntries.AsNoTracking(), tenantId).Where(entry => ids.Contains(entry.DrawId));
        if (onlyDrawn) entryRows = entryRows.Where(entry => db.PrizeDrawPicks.Any(pick => pick.DrawId == entry.DrawId && pick.ParticipantId == entry.ParticipantId));
        var entries = (await entryRows.ToListAsync(cancellationToken)).ToLookup(entry => entry.DrawId);
        var picks = (await Of(db.PrizeDrawPicks.AsNoTracking(), tenantId).Where(pick => ids.Contains(pick.DrawId)).ToListAsync(cancellationToken))
            .ToLookup(pick => pick.DrawId);
        var photos = (await Of(db.PrizeDrawPhotos.AsNoTracking(), tenantId).Where(photo => ids.Contains(photo.DrawId))
                .Select(photo => new { photo.DrawId, photo.Prize }).ToListAsync(cancellationToken))
            .ToLookup(photo => photo.DrawId, photo => photo.Prize);
        return draws.Select(draw => DrawRows.Read(draw, entries[draw.Id], picks[draw.Id], photos[draw.Id])).ToArray();
    }

    private static IQueryable<T> Of<T>(IQueryable<T> query, Guid? tenantId) where T : class => tenantId is { } company ? query.OfCompany(company) : query;
}
