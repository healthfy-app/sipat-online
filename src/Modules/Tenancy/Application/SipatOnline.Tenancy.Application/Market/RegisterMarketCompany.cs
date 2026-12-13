using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;

namespace SipatOnline.Tenancy.Application.Market;

/// <summary>
/// The operation writes down a company of the market. It always says where the information was read: a company with no
/// reference is not kept, so everything on the map can be checked.
/// </summary>
public sealed class RegisterMarketCompany(ICurrentActor actor, ITenantContext tenantContext, IMarketCompanyStore store, TimeProvider clock)
    : IUseCase<RegisterMarketCompanyCommand, Guid>
{
    public async Task<Result<Guid>> HandleAsync(RegisterMarketCompanyCommand command, CancellationToken cancellationToken)
    {
        if (!PlatformOperation.IsAsking(actor, tenantContext)) return Result<Guid>.Failure(TenancyErrors.MarketForbidden);

        var company = MarketCompanyRules.Check(command, clock.GetUtcNow());
        if (!company.IsSuccess) return Result<Guid>.Failure(company.Error);
        await store.AddAsync([company.Value], cancellationToken);
        return Result<Guid>.Success(company.Value.Id);
    }
}
