using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Games;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Infrastructure.Games;

public sealed class EfGameStore(PlatformDbContext db) : IGameStore
{
    public async Task AddAsync(GameModule module, CancellationToken cancellationToken)
    {
        var row = new GameModuleEntity { Id = module.Id, CreatedAt = module.CreatedAt, TenantId = module.TenantId, CreatedBy = module.CreatedBy };
        row.Take(module);
        db.GameModules.Add(row);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> UpdateAsync(GameModule module, CancellationToken cancellationToken)
    {
        var row = await db.GameModules.SingleOrDefaultAsync(game => game.Id == module.Id, cancellationToken);
        if (row is null) return false;
        row.Take(module);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteAsync(Guid moduleId, CancellationToken cancellationToken)
    {
        var row = await db.GameModules.SingleOrDefaultAsync(game => game.Id == moduleId, cancellationToken);
        if (row is null) return false;
        // where it was used goes with it (cascade)
        db.GameModules.Remove(row);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<IReadOnlyList<Guid>> SetCountsForRankingAsync(IReadOnlyCollection<Guid> moduleIds, bool counts, CancellationToken cancellationToken)
    {
        var others = await db.GameModules.Where(game => moduleIds.Contains(game.Id) && game.CountsForRanking != counts)
            .Select(game => game.Id).ToListAsync(cancellationToken);
        await db.GameModules.Where(game => others.Contains(game.Id))
            .ExecuteUpdateAsync(change => change.SetProperty(game => game.CountsForRanking, counts), cancellationToken);
        return others;
    }
}
