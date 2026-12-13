using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;

namespace SipatOnline.Tenancy.Application.Market;

/// <summary>The operation takes a company off its market: written by mistake, or one that became a client.</summary>
public sealed class RemoveMarketCompany(ICurrentActor actor, ITenantContext tenantContext, IMarketCompanyStore store)
    : IUseCase<RemoveMarketCompanyCommand, bool>
{
    public async Task<Result<bool>> HandleAsync(RemoveMarketCompanyCommand command, CancellationToken cancellationToken)
    {
        if (!PlatformOperation.IsAsking(actor, tenantContext)) return Result<bool>.Failure(TenancyErrors.MarketForbidden);

        return await store.RemoveAsync(command.Id, cancellationToken)
            ? Result<bool>.Success(true)
            : Result<bool>.Failure(TenancyErrors.MarketNotFound);
    }
}
