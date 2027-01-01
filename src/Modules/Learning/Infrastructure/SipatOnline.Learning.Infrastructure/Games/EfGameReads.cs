using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Games;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Infrastructure.Catalog;

namespace SipatOnline.Learning.Infrastructure.Games;

public sealed class EfGameReads(PlatformDbContext db) : IGameReads
{
    public Task<IReadOnlyList<LibraryGameModule>> ListAsync(CancellationToken cancellationToken) =>
        WithUsesAsync(db.GameModules, db.PlatformCourseModuleLinks, db.PlatformVideoCheckpoints, cancellationToken);

    public Task<IReadOnlyList<LibraryGameModule>> ListForAsync(Guid companyId, CancellationToken cancellationToken)
    {
        // where a game is used has no company of its own: it is the one of the training
        var courses = db.PlatformCourses.OfCompany(companyId);
        return WithUsesAsync(
            db.GameModules.OfThePlatform().Concat(db.GameModules.OfCompany(companyId)),
            db.PlatformCourseModuleLinks.Where(link => courses.Any(course => course.Id == link.CourseId)),
            db.PlatformVideoCheckpoints.Where(checkpoint => courses.Any(course => course.Id == checkpoint.CourseId)),
            cancellationToken);
    }

    private static async Task<IReadOnlyList<LibraryGameModule>> WithUsesAsync(
        IQueryable<GameModuleEntity> listed,
        IQueryable<PlatformCourseModuleLinkEntity> links,
        IQueryable<PlatformVideoCheckpointEntity> checkpoints,
        CancellationToken cancellationToken)
    {
        var games = await listed.AsNoTracking().OrderBy(game => game.Title).ThenBy(game => game.Id).ToListAsync(cancellationToken);
        var between = await UsesAsync(links.Select(link => link.ModuleId), cancellationToken);
        var middle = await UsesAsync(checkpoints.Select(checkpoint => checkpoint.ModuleId), cancellationToken);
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

    public Task<Page<UsingTraining>> TrainingsAsync(Guid moduleId, ListAsked list, CancellationToken cancellationToken) =>
        db.TrainingsUsingAsync(
            db.PlatformCourseModuleLinks.Where(link => link.ModuleId == moduleId).Select(link => link.CourseId)
                .Union(db.PlatformVideoCheckpoints.Where(checkpoint => checkpoint.ModuleId == moduleId).Select(checkpoint => checkpoint.CourseId)),
            list, cancellationToken);

    private static Task<Dictionary<Guid, int>> UsesAsync(IQueryable<Guid> moduleIds, CancellationToken cancellationToken) =>
        moduleIds.GroupBy(id => id)
            .Select(group => new { ModuleId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(item => item.ModuleId, item => item.Count, cancellationToken);
}
