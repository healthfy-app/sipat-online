using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Learning.Draws;
using SipatOnline.Learning.Application.Draws;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Learning.Infrastructure.Draws;

/// <summary>The draws in their three tables: the draw, its urn and its picks. Only keeps and reads; the rules are in the use cases.</summary>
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
            .ToDictionaryAsync(entry => entry.DrawId, entry => new DrawEntry(entry.ParticipantId, entry.UnitId, entry.DaysDone, entry.Chances), cancellationToken);

    public async Task AddAsync(PrizeDraw draw, IReadOnlyList<DrawPhoto> photos, CancellationToken cancellationToken)
    {
        db.PrizeDraws.Add(new PrizeDrawEntity
        {
            Id = draw.Id,
            TenantId = draw.TenantId,
            SipatEventId = draw.SipatEventId,
            Mode = (int)draw.Mode,
            Rule = (int)draw.Rule,
            Chances = (int)draw.Chances,
            Prizes = draw.Prizes,
            UnitIds = string.Join(',', draw.UnitIds.Select(unit => unit.ToString("D"))),
            Status = (int)draw.Status,
            CreatedAt = draw.CreatedAt,
            CreatedBy = draw.CreatedBy,
            PublishedAt = draw.PublishedAt,
            PrizeNames = string.Join('\n', draw.PrizeNames),
            UrnCode = draw.UrnCode,
            Name = draw.Name,
        });
        db.PrizeDrawEntries.AddRange(draw.Entries.Select(entry => new PrizeDrawEntryEntity
        {
            DrawId = draw.Id,
            ParticipantId = entry.PersonId,
            TenantId = draw.TenantId,
            UnitId = entry.UnitId,
            DaysDone = entry.DaysDone,
            Chances = entry.Chances,
        }));
        db.PrizeDrawPhotos.AddRange(photos.Select(photo => new PrizeDrawPhotoEntity
        {
            DrawId = draw.Id,
            Prize = photo.Prize,
            TenantId = draw.TenantId,
            Data = photo.Data,
            ContentType = photo.ContentType,
        }));
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<DrawPhoto?> PhotoAsync(Guid tenantId, Guid drawId, int prize, CancellationToken cancellationToken) =>
        await db.PrizeDrawPhotos.AsNoTracking().OfCompany(tenantId).Where(photo => photo.DrawId == drawId && photo.Prize == prize)
            .Select(photo => new DrawPhoto(photo.Prize, photo.Data, photo.ContentType)).SingleOrDefaultAsync(cancellationToken);

    public async Task<bool> TryAddPickAsync(Guid tenantId, Guid drawId, DrawPick pick, CancellationToken cancellationToken)
    {
        var row = new PrizeDrawPickEntity
        {
            DrawId = drawId,
            Order = pick.Order,
            TenantId = tenantId,
            Round = pick.Round,
            ParticipantId = pick.PersonId,
            Kind = (int)pick.Kind,
            At = pick.At,
            Ticket = pick.Ticket,
            Tickets = pick.Tickets,
            By = pick.By,
        };
        db.PrizeDrawPicks.Add(row);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (exception.InnerException is Npgsql.PostgresException { SqlState: Npgsql.PostgresErrorCodes.UniqueViolation })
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
        if (row is null)
        {
            row = new PrizeDrawEntity { Id = draw.Id, TenantId = draw.TenantId, SipatEventId = draw.SipatEventId, CreatedAt = draw.CreatedAt, CreatedBy = draw.CreatedBy };
            db.PrizeDraws.Add(row);
        }

        row.Mode = (int)draw.Mode;
        row.Rule = (int)draw.Rule;
        row.Chances = (int)draw.Chances;
        row.Prizes = draw.Prizes;
        row.UnitIds = string.Join(',', draw.UnitIds.Select(unit => unit.ToString("D")));
        row.Status = (int)DrawStatus.Scheduled;
        row.PrizeNames = string.Join('\n', draw.PrizeNames);
        row.UrnCode = string.Empty;
        row.Name = draw.Name;
        row.DayId = draw.DayId;
        row.Time = draw.Time;
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await db.PrizeDrawPhotos.OfCompany(draw.TenantId).Where(photo => photo.DrawId == draw.Id).ExecuteDeleteAsync(cancellationToken);
        db.PrizeDrawPhotos.AddRange(photos.Select(photo => new PrizeDrawPhotoEntity
        {
            DrawId = draw.Id,
            Prize = photo.Prize,
            TenantId = draw.TenantId,
            Data = photo.Data,
            ContentType = photo.ContentType,
        }));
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
        db.PrizeDrawEntries.AddRange(entries.Select(entry => new PrizeDrawEntryEntity
        {
            DrawId = drawId,
            ParticipantId = entry.PersonId,
            TenantId = tenantId,
            UnitId = entry.UnitId,
            DaysDone = entry.DaysDone,
            Chances = entry.Chances,
        }));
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
        return draws.Select(draw => new PrizeDraw(draw.Id, draw.TenantId, draw.SipatEventId, (DrawMode)draw.Mode, (DrawRule)draw.Rule,
                (DrawChances)draw.Chances, draw.Prizes,
                draw.UnitIds.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(Guid.Parse).ToArray(),
                (DrawStatus)draw.Status, draw.CreatedAt, draw.CreatedBy, draw.PublishedAt,
                entries[draw.Id].Select(entry => new DrawEntry(entry.ParticipantId, entry.UnitId, entry.DaysDone, entry.Chances)).ToArray(),
                picks[draw.Id].OrderBy(pick => pick.Order)
                    .Select(pick => new DrawPick(pick.Order, pick.Round, pick.ParticipantId, (DrawPickKind)pick.Kind, pick.At, pick.Ticket, pick.Tickets, pick.By)).ToArray(),
                draw.PrizeNames.Split('\n', StringSplitOptions.RemoveEmptyEntries), draw.UrnCode, photos[draw.Id].Order().ToArray(), draw.Name, draw.DayId, draw.Time))
            .ToArray();
    }

    private static IQueryable<T> Of<T>(IQueryable<T> query, Guid? tenantId) where T : class => tenantId is { } company ? query.OfCompany(company) : query;
}
