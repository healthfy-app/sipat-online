using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Games;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Infrastructure.Games;

public sealed class EfGameReads(PlatformDbContext db) : IGameReads
{
    public async Task<IReadOnlyList<LibraryGameModule>> ListAsync(CancellationToken cancellationToken)
    {
        var games = await db.GameModules.AsNoTracking().OrderBy(game => game.Title).ThenBy(game => game.Id).ToListAsync(cancellationToken);
        var between = await UsesAsync(db.PlatformCourseModuleLinks.AsNoTracking().Select(link => link.ModuleId), cancellationToken);
        var middle = await UsesAsync(db.PlatformVideoCheckpoints.AsNoTracking().Select(checkpoint => checkpoint.ModuleId), cancellationToken);
        return games
            .Select(game => new LibraryGameModule(game.ToDomain(), between.GetValueOrDefault(game.Id) + middle.GetValueOrDefault(game.Id)))
            .ToArray();
    }

    public async Task<GameModule?> FindAsync(Guid moduleId, CancellationToken cancellationToken) =>
        (await db.GameModules.AsNoTracking().SingleOrDefaultAsync(game => game.Id == moduleId, cancellationToken))?.ToDomain();

    public async Task<IReadOnlyList<GameModule>> FindManyAsync(IReadOnlyCollection<Guid> moduleIds, CancellationToken cancellationToken) =>
        moduleIds.Count == 0 ? []
            : [.. (await db.GameModules.AsNoTracking().Where(game => moduleIds.Contains(game.Id)).ToListAsync(cancellationToken)).Select(game => game.ToDomain())];

    public async Task<bool> AllExistAsync(IReadOnlyCollection<Guid> moduleIds, CancellationToken cancellationToken) =>
        moduleIds.Count == 0 ||
        await db.GameModules.CountAsync(game => moduleIds.Contains(game.Id), cancellationToken) == moduleIds.Count;

    public async Task<IReadOnlyDictionary<Guid, string>> ForeignAsync(IReadOnlyCollection<Guid> moduleIds, Guid? companyId, CancellationToken cancellationToken) =>
        moduleIds.Count == 0 ? new Dictionary<Guid, string>()
            : await db.GameModules.AcrossCompanies()
                .Where(game => moduleIds.Contains(game.Id) && game.TenantId != null && game.TenantId != companyId)
                .ToDictionaryAsync(game => game.Id, game => game.Title, cancellationToken);

    private static Task<Dictionary<Guid, int>> UsesAsync(IQueryable<Guid> moduleIds, CancellationToken cancellationToken) =>
        moduleIds.GroupBy(id => id)
            .Select(group => new { ModuleId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(item => item.ModuleId, item => item.Count, cancellationToken);
}
