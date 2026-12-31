using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.GameMetrics;

/// <summary>Who played a game of the library, of every company together, for the operation.</summary>
public sealed class ListLibraryGamePlayers(CatalogAccess access, IGamePlayers players) : IUseCase<ListLibraryGamePlayersQuery, Page<LibraryGamePlayer>>
{
    public async Task<Result<Page<LibraryGamePlayer>>> HandleAsync(ListLibraryGamePlayersQuery query, CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess) return permission.Error;
        return Result<Page<LibraryGamePlayer>>.Success(await players.InEveryCompanyAsync(query.GameId, query.List, cancellationToken));
    }
}
