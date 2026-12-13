using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;

namespace SipatOnline.Tenancy.Application.Payments;

public sealed class GetBoletoAccount(ICurrentActor actor, ITenantContext tenantContext, IBoletoAccountStore accounts, IBoletoPulse pulse)
    : IUseCase<GetBoletoAccountQuery, BoletoAccountView>
{
    public async Task<Result<BoletoAccountView>> HandleAsync(GetBoletoAccountQuery query, CancellationToken cancellationToken) =>
        PlatformOperation.IsAsking(actor, tenantContext)
            ? Result<BoletoAccountView>.Success(BoletoAccountView.Of(accounts.CanKeep, await accounts.FindAsync(cancellationToken),
                await pulse.ReadAsync(cancellationToken)))
            : Result<BoletoAccountView>.Failure(PaymentAccountErrors.Forbidden);
}
