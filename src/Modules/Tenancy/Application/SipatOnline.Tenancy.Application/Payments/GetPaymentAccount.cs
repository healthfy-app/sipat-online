using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>The account that charges for the site, as the operation may see it: never a secret, and the last signs of it.</summary>
public sealed class GetPaymentAccount(ICurrentActor actor, ITenantContext tenantContext, IPaymentAccountStore accounts, IPaymentPulse pulse)
    : IUseCase<GetPaymentAccountQuery, PaymentAccountView>
{
    public async Task<Result<PaymentAccountView>> HandleAsync(GetPaymentAccountQuery query, CancellationToken cancellationToken) =>
        PlatformOperation.IsAsking(actor, tenantContext)
            ? Result<PaymentAccountView>.Success(PaymentAccountView.Of(accounts.CanKeep, await accounts.FindAsync(cancellationToken),
                await pulse.ReadAsync(cancellationToken)))
            : Result<PaymentAccountView>.Failure(PaymentAccountErrors.Forbidden);
}
