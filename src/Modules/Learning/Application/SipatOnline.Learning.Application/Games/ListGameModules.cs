using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Reach;

namespace SipatOnline.Learning.Application.Games;

/// <summary>The whole library, with how many places use each game: the companies' own too, and whose each of those is.</summary>
public sealed class ListGameModules(CatalogAccess access, IGameReads games, ICompanyDirectory companies)
    : IUseCase<ListGameModulesQuery, IReadOnlyList<LibraryGameModule>>
{
    public async Task<Result<IReadOnlyList<LibraryGameModule>>> HandleAsync(ListGameModulesQuery query, CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess) return permission.Error;

        var library = await games.ListAsync(cancellationToken);
        var names = await companies.NamesAsync(library.Select(item => item.Module.TenantId).OfType<Guid>().ToHashSet(), cancellationToken);
        return Result<IReadOnlyList<LibraryGameModule>>.Success(
            [.. library.Select(item => item with { CompanyName = item.Module.TenantId is { } company ? names.GetValueOrDefault(company) : null })]);
    }
}
