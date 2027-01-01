using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.GameMetrics;

/// <summary>Who is behind the number of people of a game.</summary>
public interface IGamePlayers
{
    /// <summary>Who finished the game in a company, of these units and of this sector (none: of any): the people <see cref="IGameMetricsReads"/> counts, once each.</summary>
    Task<Page<GamePlayer>> OfGameAsync(Guid companyId, Guid gameId, PeopleScope scope, Guid? sectorId, ListAsked list, CancellationToken cancellationToken);

    /// <summary>Who finished the game in any company, once each.</summary>
    Task<Page<LibraryGamePlayer>> InEveryCompanyAsync(Guid gameId, ListAsked list, CancellationToken cancellationToken);
}
