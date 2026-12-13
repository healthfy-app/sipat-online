using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>The same check the server does by itself in each round of the boletos, at the operation's word.</summary>
public sealed class CheckBoletoAccount(IUseCase<GetBoletoAccountQuery, BoletoAccountView> read, BoletoCheckup checkup)
    : IUseCase<CheckBoletoAccountCommand, BoletoAccountView>
{
    public async Task<Result<BoletoAccountView>> HandleAsync(CheckBoletoAccountCommand command, CancellationToken cancellationToken)
    {
        // who may read the account may have it checked: a refusal here is the answer
        var before = await read.HandleAsync(new GetBoletoAccountQuery(), cancellationToken);
        if (!before.IsSuccess) return before;
        await checkup.RunAsync(cancellationToken);
        return await read.HandleAsync(new GetBoletoAccountQuery(), cancellationToken);
    }
}
