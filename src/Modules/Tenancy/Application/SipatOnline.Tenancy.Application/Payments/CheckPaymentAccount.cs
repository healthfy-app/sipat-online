using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>
/// The same check the server does by itself every few minutes, at the operation's word, and with it how the account stands at
/// the gateway. Notices that stopped coming are registered again on the way.
/// </summary>
public sealed class CheckPaymentAccount(IUseCase<GetPaymentAccountQuery, PaymentAccountView> read, PaymentCheckup checkup, IPaymentAccountStore accounts,
    IPaymentAccountDesk desk)
    : IUseCase<CheckPaymentAccountCommand, PaymentAccountView>
{
    public async Task<Result<PaymentAccountView>> HandleAsync(CheckPaymentAccountCommand command, CancellationToken cancellationToken)
    {
        // who may read the account may have it checked: a refusal here is the answer
        var before = await read.HandleAsync(new GetPaymentAccountQuery(), cancellationToken);
        if (!before.IsSuccess) return before;

        var isIn = await checkup.RunAsync(cancellationToken);
        var standing = isIn && await accounts.FindAsync(cancellationToken) is { } account ? await desk.PrepareAsync(account, false, cancellationToken) : null;
        var after = await read.HandleAsync(new GetPaymentAccountQuery(), cancellationToken);
        return after.IsSuccess ? Result<PaymentAccountView>.Success(after.Value with { Standing = standing }) : after;
    }
}
