using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Persistence.Identity;
using SipatOnline.Learning.Application.GameMetrics;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Infrastructure.GameMetrics;

public sealed class EfGamePlayers(PlatformDbContext db) : IGamePlayers
{
    public Task<Page<GamePlayer>> OfGameAsync(Guid companyId, Guid gameId, PeopleScope scope, Guid? sectorId, ListAsked list, CancellationToken cancellationToken) =>
        Players(db.FinishedGamesOf(companyId, scope, sectorId), gameId, list)
            .PageAsync(list.Page, row => new GamePlayer(row.Fact.PersonId, row.Name, row.Login, row.Unit, row.Sector, row.Fact.Stars, row.Fact.Points, row.Fact.Last), cancellationToken);

    public async Task<Page<LibraryGamePlayer>> InEveryCompanyAsync(Guid gameId, ListAsked list, CancellationToken cancellationToken)
    {
        using var across = db.AcrossCompanies();
        return await Players(db.LearningActivityOutcomes.Finished(), gameId, list)
            .PageAsync(list.Page, row => new LibraryGamePlayer(row.Fact.PersonId, row.Name, row.Login, row.Fact.CompanyId, row.Company, row.Fact.Stars, row.Fact.Points, row.Fact.Last), cancellationToken);
    }

    private IOrderedQueryable<OfPerson<BestPlay>> Players(IQueryable<LearningActivityOutcomeEntity> finished, Guid gameId, ListAsked list)
    {
        // the same game can be in more than one day: whoever finished it twice is one person, with the best of the two
        var rows = finished.AsNoTracking().Where(item => item.GameModuleId == gameId)
            .GroupBy(item => new { item.ParticipantId, item.TenantId })
            .Select(made => new BestPlay
            {
                PersonId = made.Key.ParticipantId,
                CompanyId = made.Key.TenantId,
                Stars = made.Max(item => item.Stars),
                Points = made.Max(item => item.Score),
                Last = made.Max(item => item.RecordedAt),
            })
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
        return ordered.ThenBy(row => row.Name).ThenBy(row => row.Fact.PersonId);
    }
}
