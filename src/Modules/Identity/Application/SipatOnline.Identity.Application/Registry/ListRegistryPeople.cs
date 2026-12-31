using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Registry;

/// <summary>
/// Who is in a unit, in a sector or in the company, by name: the people the lists of the company count. A coordinator has
/// only the ones of their units, whatever they ask for.
/// </summary>
public sealed class ListRegistryPeople(RegistryAccess access, IRegistryQueries queries) : IUseCase<ListRegistryPeopleQuery, Page<RegistryPerson>>
{
    public async Task<Result<Page<RegistryPerson>>> HandleAsync(ListRegistryPeopleQuery query, CancellationToken cancellationToken)
    {
        var caller = await access.ReaderAsync(cancellationToken);
        if (!caller.IsSuccess) return caller.Error;
        var (tenant, reach) = caller.Value;
        return Result<Page<RegistryPerson>>.Success(await queries.PeopleAsync(tenant, reach.Narrow(query.Scope), query.SectorId, query.List, cancellationToken));
    }
}
