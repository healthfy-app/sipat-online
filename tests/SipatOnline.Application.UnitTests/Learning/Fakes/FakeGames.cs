using SipatOnline.Learning.Application.Games;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>The games in memory, with the pictures sent for them and where they were put; every change goes to the journal.</summary>
internal sealed class FakeGames(List<string> journal) : IGameReads, IGameStore, IGamePlacements, IGameImages
{
    public Dictionary<Guid, GameModule> Kept { get; } = [];

    public Dictionary<Guid, GameImage> Images { get; } = [];

    public IReadOnlyList<CourseModulePlacement> Between { get; private set; } = [];

    public IReadOnlyList<VideoCheckpoint> InTheMiddle { get; private set; } = [];

    public Task<IReadOnlyList<LibraryGameModule>> ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<LibraryGameModule>>(
            [.. Kept.Values.OrderBy(game => game.Title, StringComparer.Ordinal).Select(game => new LibraryGameModule(game, 3))]);

    Task<GameModule?> IGameReads.FindAsync(Guid moduleId, CancellationToken cancellationToken) => Task.FromResult(Kept.GetValueOrDefault(moduleId));

    public Task<bool> AllExistAsync(IReadOnlyCollection<Guid> moduleIds, CancellationToken cancellationToken) =>
        Task.FromResult(moduleIds.All(Kept.ContainsKey));

    public Task AddAsync(GameModule module, CancellationToken cancellationToken)
    {
        journal.Add("game:add");
        Kept.Add(module.Id, module);
        return Task.CompletedTask;
    }

    public Task<bool> UpdateAsync(GameModule module, CancellationToken cancellationToken)
    {
        journal.Add("game:update");
        if (!Kept.ContainsKey(module.Id)) return Task.FromResult(false);
        Kept[module.Id] = module;
        return Task.FromResult(true);
    }

    public Task<bool> DeleteAsync(Guid moduleId, CancellationToken cancellationToken)
    {
        journal.Add("game:delete");
        return Task.FromResult(Kept.Remove(moduleId));
    }

    public Task<int> SetCountsForRankingAsync(IReadOnlyCollection<Guid> moduleIds, bool counts, CancellationToken cancellationToken)
    {
        journal.Add("game:ranking");
        var changed = Kept.Values.Where(game => moduleIds.Contains(game.Id) && game.CountsForRanking != counts).ToArray();
        foreach (var game in changed) Kept[game.Id] = game with { CountsForRanking = counts };
        return Task.FromResult(changed.Length);
    }

    public Task SetBetweenVideosAsync(Guid courseId, IReadOnlyList<CourseModulePlacement> placements, CancellationToken cancellationToken)
    {
        journal.Add("game:between");
        Between = placements;
        return Task.CompletedTask;
    }

    public Task SetInTheMiddleAsync(Guid courseId, Guid videoId, IReadOnlyList<VideoCheckpoint> checkpoints, CancellationToken cancellationToken)
    {
        journal.Add("game:middle");
        InTheMiddle = checkpoints;
        return Task.CompletedTask;
    }

    public Task AddAsync(GameImage image, CancellationToken cancellationToken)
    {
        journal.Add("image:add");
        Images.Add(image.Id, image);
        return Task.CompletedTask;
    }

    Task<GameImage?> IGameImages.FindAsync(Guid imageId, CancellationToken cancellationToken) => Task.FromResult(Images.GetValueOrDefault(imageId));
}
