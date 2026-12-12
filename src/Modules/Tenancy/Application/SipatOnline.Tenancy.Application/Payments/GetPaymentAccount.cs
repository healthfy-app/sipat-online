using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;

namespace SipatOnline.Tenancy.Application.Payments;

public sealed class GetPaymentAccount(ICurrentActor actor, ITenantContext tenantContext, IPaymentAccountStore accounts)
    : IUseCase<GetPaymentAccountQuery, PaymentAccountView>
{
    public async Task<Result<PaymentAccountView>> HandleAsync(GetPaymentAccountQuery query, CancellationToken cancellationToken) =>
        PlatformOperation.IsAsking(actor, tenantContext)
            ? Result<PaymentAccountView>.Success(PaymentAccountView.Of(accounts.CanKeep, await accounts.FindAsync(cancellationToken)))
            : Result<PaymentAccountView>.Failure(PaymentAccountErrors.Forbidden);
}
