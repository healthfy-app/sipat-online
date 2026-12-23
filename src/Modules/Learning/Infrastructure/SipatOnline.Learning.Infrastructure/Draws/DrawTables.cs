using Microsoft.EntityFrameworkCore;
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

namespace SipatOnline.Learning.Infrastructure.Draws;

/// <summary>Reads whole draws out of their tables: the draw, its urn, its rounds and which prizes have a photo.</summary>
internal static class DrawTables
{
    /// <param name="tenantId">The company of the draws; none only for the platform's own work, over every company.</param>
    /// <param name="onlyDrawn">Reads, of each urn, only the entries of the people drawn (see <see cref="DrawOutline"/>).</param>
    public static async Task<IReadOnlyList<PrizeDraw>> LoadDrawsAsync(
        this PlatformDbContext db, IQueryable<PrizeDrawEntity> query, Guid? tenantId, CancellationToken cancellationToken, bool onlyDrawn = false)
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
