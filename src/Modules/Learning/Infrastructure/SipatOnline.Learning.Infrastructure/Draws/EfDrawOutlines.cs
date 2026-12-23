using Microsoft.EntityFrameworkCore;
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

namespace SipatOnline.Learning.Infrastructure.Draws;

/// <summary>The draws of a company for the lists: of each urn, only its size and the people drawn leave the database.</summary>
public sealed class EfDrawOutlines(PlatformDbContext db) : IDrawOutlines
{
    public async Task<IReadOnlyList<DrawOutline>> OfCompanyAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var draws = await db.LoadDrawsAsync(db.PrizeDraws.AsNoTracking().OfCompany(tenantId), tenantId, cancellationToken, onlyDrawn: true);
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
}
