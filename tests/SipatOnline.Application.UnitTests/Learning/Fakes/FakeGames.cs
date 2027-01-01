using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Games;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>The games in memory, with the pictures sent for them; every change goes to the journal.</summary>
internal sealed class FakeGames(List<string> journal) : IGameReads, IGameStore, IGameImages
{
    public Dictionary<Guid, GameModule> Kept { get; } = [];

    public Dictionary<Guid, GameImage> Images { get; } = [];

    public Task<IReadOnlyList<LibraryGameModule>> ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<LibraryGameModule>>(
            [.. Kept.Values.OrderBy(game => game.Title, StringComparer.Ordinal).Select(game => new LibraryGameModule(game, 3))]);

    public async Task<IReadOnlyList<LibraryGameModule>> ListForAsync(Guid companyId, CancellationToken cancellationToken) =>
        [.. (await ListAsync(cancellationToken)).Where(item => item.Module.IsFor(companyId))];

    Task<GameModule?> IGameReads.FindAsync(Guid moduleId, CancellationToken cancellationToken) => Task.FromResult(Kept.GetValueOrDefault(moduleId));

    public Task<IReadOnlyList<GameModule>> FindManyAsync(IReadOnlyCollection<Guid> moduleIds, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<GameModule>>([.. Kept.Values.Where(game => moduleIds.Contains(game.Id))]);

    public Task<bool> AllExistAsync(IReadOnlyCollection<Guid> moduleIds, CancellationToken cancellationToken) =>
        Task.FromResult(moduleIds.All(Kept.ContainsKey));

    public Task<IReadOnlyDictionary<Guid, string>> ForeignAsync(IReadOnlyCollection<Guid> moduleIds, Guid? companyId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyDictionary<Guid, string>>(Kept.Values
            .Where(game => moduleIds.Contains(game.Id) && game.TenantId is { } owner && owner != companyId).ToDictionary(game => game.Id, game => game.Title));

    public Task<Page<UsingTraining>> TrainingsAsync(Guid moduleId, ListAsked list, CancellationToken cancellationToken) =>
        Task.FromResult(list.Page.Of([new UsingTraining(moduleId, "SIPAT 2026", null, null, null, null, null)], 1));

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

    public Task<IReadOnlyList<Guid>> SetCountsForRankingAsync(IReadOnlyCollection<Guid> moduleIds, bool counts, CancellationToken cancellationToken)
    {
        journal.Add("game:ranking");
        var changed = Kept.Values.Where(game => moduleIds.Contains(game.Id) && game.CountsForRanking != counts).ToArray();
        foreach (var game in changed) Kept[game.Id] = game with { CountsForRanking = counts };
        return Task.FromResult<IReadOnlyList<Guid>>([.. changed.Select(game => game.Id)]);
    }

    public Task AddAsync(GameImage image, CancellationToken cancellationToken)
    {
        journal.Add("image:add");
        Images.Add(image.Id, image);
        return Task.CompletedTask;
    }

    Task<GameImage?> IGameImages.FindAsync(Guid imageId, CancellationToken cancellationToken) => Task.FromResult(Images.GetValueOrDefault(imageId));
}
