using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Learning.Application.Games;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.DevelopmentData.Demo;

/// <summary>The games of the demonstration, in the library and in the trainings of its companies, all or none.</summary>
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
            if (await db.GameModules.AnyAsync(item => item.Id == id, cancellationToken)) continue;
            await games.AddAsync(new GameModule(id, game.Title, game.Type, game.Questions, clock.GetUtcNow(), game.Content), cancellationToken);
        }

        await activities.PlaceAsync(ids, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
