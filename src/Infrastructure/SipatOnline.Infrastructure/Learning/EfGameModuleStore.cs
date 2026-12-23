using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Games;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Infrastructure.Learning;

public sealed class EfGameModuleStore(PlatformDbContext dbContext) : IGameModuleStore
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<IReadOnlyList<LibraryGameModule>> ListAsync(CancellationToken cancellationToken)
    {
        var modules = await dbContext.GameModules.AsNoTracking()
            .OrderBy(module => module.Title)
            .ThenBy(module => module.Id)
            .ToListAsync(cancellationToken);
        var courseUsage = await dbContext.PlatformCourseModuleLinks.AsNoTracking()
            .GroupBy(link => link.ModuleId)
            .Select(group => new { ModuleId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(item => item.ModuleId, item => item.Count, cancellationToken);
        var videoUsage = await dbContext.PlatformVideoCheckpoints.AsNoTracking()
            .GroupBy(checkpoint => checkpoint.ModuleId)
            .Select(group => new { ModuleId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(item => item.ModuleId, item => item.Count, cancellationToken);
        return modules
            .Select(module => new LibraryGameModule(
                ToDomain(module),
                courseUsage.GetValueOrDefault(module.Id) + videoUsage.GetValueOrDefault(module.Id)))
            .ToArray();
    }

    public async Task<GameModule?> FindAsync(Guid moduleId, CancellationToken cancellationToken)
    {
        var module = await dbContext.GameModules.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == moduleId, cancellationToken);
        return module is null ? null : ToDomain(module);
    }

    public async Task AddAsync(GameModule module, CancellationToken cancellationToken)
    {
        dbContext.GameModules.Add(new GameModuleEntity
        {
            Id = module.Id,
            Title = module.Title,
            GameType = (int)module.GameType,
            QuestionsJson = JsonSerializer.Serialize(module.Questions, JsonOptions),
            ContentJson = module.Content is null ? null : JsonSerializer.Serialize(module.Content, JsonOptions),
            CreatedAt = module.CreatedAt,
            TenantId = module.TenantId,
            CountsForRanking = module.CountsForRanking,
            Difficulty = (int)module.Difficulty,
            CreatedBy = module.CreatedBy
        });
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> UpdateAsync(GameModule module, CancellationToken cancellationToken)
    {
        var entity = await dbContext.GameModules
            .SingleOrDefaultAsync(item => item.Id == module.Id, cancellationToken);
        if (entity is null)
        {
            return false;
        }

        entity.Title = module.Title;
        entity.GameType = (int)module.GameType;
        entity.QuestionsJson = JsonSerializer.Serialize(module.Questions, JsonOptions);
        entity.ContentJson = module.Content is null ? null : JsonSerializer.Serialize(module.Content, JsonOptions);
        entity.CountsForRanking = module.CountsForRanking;
        entity.Difficulty = (int)module.Difficulty;
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteAsync(Guid moduleId, CancellationToken cancellationToken)
    {
        var entity = await dbContext.GameModules
            .SingleOrDefaultAsync(item => item.Id == moduleId, cancellationToken);
        if (entity is null)
        {
            return false;
        }

        dbContext.GameModules.Remove(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> AllExistAsync(
        IReadOnlyCollection<Guid> moduleIds,
        CancellationToken cancellationToken) =>
        moduleIds.Count == 0 ||
        await dbContext.GameModules.CountAsync(module => moduleIds.Contains(module.Id), cancellationToken) ==
        moduleIds.Count;

    public Task<int> SetCountsForRankingAsync(IReadOnlyCollection<Guid> moduleIds, bool counts, CancellationToken cancellationToken) =>
        dbContext.GameModules.Where(module => moduleIds.Contains(module.Id) && module.CountsForRanking != counts)
            .ExecuteUpdateAsync(change => change.SetProperty(module => module.CountsForRanking, counts), cancellationToken);

    public async Task SetCoursePlacementsAsync(
        Guid courseId,
        IReadOnlyList<CourseModulePlacement> placements,
        CancellationToken cancellationToken)
    {
        var existing = await dbContext.PlatformCourseModuleLinks
            .Where(link => link.CourseId == courseId)
            .ToListAsync(cancellationToken);
        dbContext.PlatformCourseModuleLinks.RemoveRange(existing);
        for (var order = 0; order < placements.Count; order++)
        {
            dbContext.PlatformCourseModuleLinks.Add(new PlatformCourseModuleLinkEntity
            {
                Id = Guid.NewGuid(),
                CourseId = courseId,
                ModuleId = placements[order].ModuleId,
                AfterVideoCount = placements[order].AfterVideoCount,
                Order = order
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task SetVideoCheckpointsAsync(
        Guid courseId,
        Guid videoId,
        IReadOnlyList<VideoCheckpoint> checkpoints,
        CancellationToken cancellationToken)
    {
        var existing = await dbContext.PlatformVideoCheckpoints
            .Where(checkpoint => checkpoint.CourseId == courseId && checkpoint.VideoId == videoId)
            .ToListAsync(cancellationToken);
        dbContext.PlatformVideoCheckpoints.RemoveRange(existing);
        foreach (var checkpoint in checkpoints)
        {
            dbContext.PlatformVideoCheckpoints.Add(new PlatformVideoCheckpointEntity
            {
                Id = Guid.NewGuid(),
                CourseId = courseId,
                VideoId = videoId,
                ModuleId = checkpoint.ModuleId,
                TimeMilliseconds = checkpoint.TimeMilliseconds
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static GameModule ToDomain(GameModuleEntity entity) =>
        new(
            entity.Id,
            entity.Title,
            (GamificationGameType)entity.GameType,
            JsonSerializer.Deserialize<GameQuestion[]>(entity.QuestionsJson, JsonOptions) ?? [],
            entity.CreatedAt,
            entity.ContentJson is null ? null : JsonSerializer.Deserialize<GameContent>(entity.ContentJson, JsonOptions),
            entity.TenantId,
            entity.CountsForRanking,
            (GameDifficulty)entity.Difficulty,
            entity.CreatedBy);
}
