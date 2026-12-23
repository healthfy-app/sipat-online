using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.GameMetrics;

/// <summary>How each game of the library goes in every company together, for the operation.</summary>
public sealed class ListLibraryGameMetrics(CatalogAccess access, IGameMetricsReads metrics)
    : IUseCase<ListLibraryGameMetricsQuery, IReadOnlyList<LibraryGameMetric>>
{
    public async Task<Result<IReadOnlyList<LibraryGameMetric>>> HandleAsync(ListLibraryGameMetricsQuery query, CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess) return permission.Error;

        var played = await metrics.OfLibraryAsync(cancellationToken);
        return Result<IReadOnlyList<LibraryGameMetric>>.Success([.. played.Select(game => game with { AverageStars = Math.Round(game.AverageStars, 1) })]);
    }
}
