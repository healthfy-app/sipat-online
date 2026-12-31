using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Persistence.Identity;
using SipatOnline.Learning.Application.GameMetrics;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Infrastructure.GameMetrics;

public sealed class EfGamePlayers(PlatformDbContext db) : IGamePlayers
{
    public async Task<Page<GamePlayer>> OfGameAsync(Guid companyId, Guid gameId, PeopleScope scope, Guid? sectorId, ListAsked list, CancellationToken cancellationToken)
    {
        // the same game can be in more than one day: whoever finished it twice is one person, with the best of the two
        var rows = db.FinishedGamesOf(companyId, scope, sectorId).AsNoTracking().Where(item => item.GameModuleId == gameId)
            .GroupBy(item => item.ParticipantId)
            .Select(made => new { PersonId = made.Key, Stars = made.Max(item => item.Stars), Points = made.Max(item => item.Score), Last = made.Max(item => item.RecordedAt) })
            .WithPeople(db, made => made.PersonId).Named(list.Words);
        var (column, down) = list.OrderOr(GamePlayer.Best);
        var ordered = column switch
        {
            GamePlayerColumn.Name => rows.ByOptional(row => row.Name, down),
            GamePlayerColumn.Unit => rows.ByOptional(row => row.Unit, down),
            GamePlayerColumn.Sector => rows.ByOptional(row => row.Sector, down),
            GamePlayerColumn.Stars => rows.By(row => row.Fact.Stars, down),
            GamePlayerColumn.PlayedAt => rows.By(row => row.Fact.Last, down),
            _ => rows.By(row => row.Fact.Points, down),
        };
        return await ordered.ThenBy(row => row.Name).ThenBy(row => row.Fact.PersonId)
            .PageAsync(list.Page, row => new GamePlayer(row.Fact.PersonId, row.Name, row.Login, row.Unit, row.Sector, row.Fact.Stars, row.Fact.Points, row.Fact.Last), cancellationToken);
    }
}
