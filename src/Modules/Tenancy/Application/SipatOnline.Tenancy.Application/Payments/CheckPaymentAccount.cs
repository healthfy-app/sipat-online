using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>The same check the server does by itself every few minutes, at the operation's word.</summary>
public sealed class CheckPaymentAccount(IUseCase<GetPaymentAccountQuery, PaymentAccountView> read, PaymentCheckup checkup)
    : IUseCase<CheckPaymentAccountCommand, PaymentAccountView>
{
    public async Task<Result<PaymentAccountView>> HandleAsync(CheckPaymentAccountCommand command, CancellationToken cancellationToken)
    {
        // who may read the account may have it checked: a refusal here is the answer
        var before = await read.HandleAsync(new GetPaymentAccountQuery(), cancellationToken);
        if (!before.IsSuccess) return before;
        await checkup.RunAsync(cancellationToken);
        return await read.HandleAsync(new GetPaymentAccountQuery(), cancellationToken);
    }
}
