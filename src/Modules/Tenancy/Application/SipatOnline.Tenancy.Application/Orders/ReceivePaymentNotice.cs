using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Payments;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>A notice with the agreed secret settles the order of its charge; the answer is false for one without it.</summary>
public sealed class ReceivePaymentNotice(IPaymentGateway gateway, IPaymentPulse pulse, IUseCase<SettlePaymentCommand, bool> settle)
    : IUseCase<ReceivePaymentNoticeCommand, bool>
{
    public async Task<Result<bool>> HandleAsync(ReceivePaymentNoticeCommand command, CancellationToken cancellationToken)
    {
        if (!await gateway.IsAuthenticAsync(command.Token, cancellationToken)) return Result<bool>.Success(false);
        await pulse.NoticedAsync(cancellationToken);
        var settled = await settle.HandleAsync(new SettlePaymentCommand(command.ChargeId), cancellationToken);
        return settled.IsSuccess ? Result<bool>.Success(true) : settled;
    }
}
