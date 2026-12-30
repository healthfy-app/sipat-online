using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Learning.Application.Games;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.DevelopmentData.Demo;

/// <summary>
/// The games of the demonstration, all or none: one of each kind in the library and in the trainings of its companies, and the
/// other photo games in the library only.
/// </summary>
public sealed class DemoGamesSeed(
    PlatformDbContext db, IGameStore games, DemoActivities activities, DemoPresentationOptions options, TimeProvider clock) : IDatabaseSeed
{
    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        if (!options.Enabled) return;
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var ids = new List<Guid>();
        foreach (var game in DemoGames.All)
        {
            var id = DemoIds.Game(game.Type);
            ids.Add(id);
            await AddAsync(id, game, cancellationToken);
        }

        foreach (var game in DemoPhotoGames.OnlyInLibrary) await AddAsync(DemoIds.Game(game.Type, game.Title), game, cancellationToken);

        await activities.PlaceAsync(ids, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private async Task AddAsync(Guid id, DemoGame game, CancellationToken token)
    {
        if (await db.GameModules.AnyAsync(item => item.Id == id, token)) return;
        await games.AddAsync(new GameModule(id, game.Title, game.Type, game.Questions, clock.GetUtcNow(), game.Content), token);
    }
}
