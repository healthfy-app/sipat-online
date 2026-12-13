using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Platform;

/// <summary>Every active unit of every company, for the operation's map.</summary>
public sealed class ListUnitPlaces(PlatformOperatorCheck operation, IUnitPlaceStore units) : IUseCase<ListUnitPlacesQuery, IReadOnlyList<UnitPlace>>
{
    public async Task<Result<IReadOnlyList<UnitPlace>>> HandleAsync(ListUnitPlacesQuery query, CancellationToken cancellationToken) =>
        operation.Allowed
            ? Result<IReadOnlyList<UnitPlace>>.Success(await units.ListAsync(cancellationToken))
            : Result<IReadOnlyList<UnitPlace>>.Failure(PlatformDirectoryErrors.CannotSeeCompanies);
}
