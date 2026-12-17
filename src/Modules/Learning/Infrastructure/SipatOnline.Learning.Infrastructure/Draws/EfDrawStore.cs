using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Learning.Draws;
using SipatOnline.Learning.Application.Draws;

namespace SipatOnline.Learning.Infrastructure.Draws;

/// <summary>The draws in their three tables: the draw, its urn and its picks. Only keeps and reads; the rules are in the use cases.</summary>
public sealed class EfDrawStore(PlatformDbContext db) : IDrawStore
{
    public async Task<PrizeDraw?> FindAsync(Guid tenantId, Guid drawId, CancellationToken cancellationToken) =>
        (await LoadAsync(db.PrizeDraws.AsNoTracking().OfCompany(tenantId).Where(draw => draw.Id == drawId), tenantId, cancellationToken)).SingleOrDefault();

    public Task<IReadOnlyList<PrizeDraw>> ListAsync(Guid tenantId, Guid? sipatEventId, CancellationToken cancellationToken)
    {
        var draws = db.PrizeDraws.AsNoTracking().OfCompany(tenantId);
        if (sipatEventId is { } training) draws = draws.Where(draw => draw.SipatEventId == training);
        return LoadAsync(draws, tenantId, cancellationToken);
    }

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
        catch (DbUpdateException)
        {
            // the place in the order was taken at the same moment: the first one stands
            db.Entry(row).State = EntityState.Detached;
            return false;
        }
    }

    public Task SetStatusAsync(Guid tenantId, Guid drawId, DrawStatus status, DateTimeOffset? publishedAt, CancellationToken cancellationToken) =>
        db.PrizeDraws.OfCompany(tenantId).Where(draw => draw.Id == drawId)
            .ExecuteUpdateAsync(set => set.SetProperty(draw => draw.Status, (int)status).SetProperty(draw => draw.PublishedAt, publishedAt), cancellationToken);

    private async Task<IReadOnlyList<PrizeDraw>> LoadAsync(IQueryable<PrizeDrawEntity> query, Guid tenantId, CancellationToken cancellationToken)
    {
        var draws = await query.OrderByDescending(draw => draw.CreatedAt).ToListAsync(cancellationToken);
        if (draws.Count == 0) return [];
        var ids = draws.Select(draw => draw.Id).ToArray();
        var entries = (await db.PrizeDrawEntries.AsNoTracking().OfCompany(tenantId).Where(entry => ids.Contains(entry.DrawId)).ToListAsync(cancellationToken))
            .ToLookup(entry => entry.DrawId);
        var picks = (await db.PrizeDrawPicks.AsNoTracking().OfCompany(tenantId).Where(pick => ids.Contains(pick.DrawId)).ToListAsync(cancellationToken))
            .ToLookup(pick => pick.DrawId);
        var photos = (await db.PrizeDrawPhotos.AsNoTracking().OfCompany(tenantId).Where(photo => ids.Contains(photo.DrawId))
                .Select(photo => new { photo.DrawId, photo.Prize }).ToListAsync(cancellationToken))
            .ToLookup(photo => photo.DrawId, photo => photo.Prize);
        return draws.Select(draw => new PrizeDraw(draw.Id, draw.TenantId, draw.SipatEventId, (DrawMode)draw.Mode, (DrawRule)draw.Rule,
                (DrawChances)draw.Chances, draw.Prizes,
                draw.UnitIds.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(Guid.Parse).ToArray(),
                (DrawStatus)draw.Status, draw.CreatedAt, draw.CreatedBy, draw.PublishedAt,
                entries[draw.Id].Select(entry => new DrawEntry(entry.ParticipantId, entry.UnitId, entry.DaysDone, entry.Chances)).ToArray(),
                picks[draw.Id].OrderBy(pick => pick.Order)
                    .Select(pick => new DrawPick(pick.Order, pick.Round, pick.ParticipantId, (DrawPickKind)pick.Kind, pick.At, pick.Ticket, pick.Tickets, pick.By)).ToArray(),
                draw.PrizeNames.Split('\n', StringSplitOptions.RemoveEmptyEntries), draw.UrnCode, photos[draw.Id].Order().ToArray()))
            .ToArray();
    }
}
