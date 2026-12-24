using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Tenancy.Application.Orders.Charging;

/// <summary>The ways to pay the site has now. Anyone asks: the checkout shows only what it can charge.</summary>
public sealed class GetPaymentsState(IPaymentGateway gateway) : IUseCase<GetPaymentsStateQuery, PaymentsState>
{
    public async Task<Result<PaymentsState>> HandleAsync(GetPaymentsStateQuery query, CancellationToken cancellationToken) =>
        Result<PaymentsState>.Success(await gateway.StateAsync(cancellationToken));
}
