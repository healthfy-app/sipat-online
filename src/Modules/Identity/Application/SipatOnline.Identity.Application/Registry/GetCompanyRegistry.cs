using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Registry;

/// <summary>
/// The units and sectors of a company and which optional profile fields it requires of a new participant. Items are only
/// ever added, renamed or put away, and the people keep what they have.
/// </summary>
public sealed class GetCompanyRegistry(RegistryAccess access, IRegistryQueries queries) : IUseCase<GetCompanyRegistryQuery, CompanyRegistry>
{
    public async Task<Result<CompanyRegistry>> HandleAsync(GetCompanyRegistryQuery query, CancellationToken cancellationToken)
    {
        var caller = await access.ReaderAsync(cancellationToken);
        return caller.IsSuccess
            ? Result<CompanyRegistry>.Success(await queries.LoadAsync(caller.Value.Tenant, caller.Value.Reach, cancellationToken))
            : Result<CompanyRegistry>.Failure(caller.Error);
    }
}
