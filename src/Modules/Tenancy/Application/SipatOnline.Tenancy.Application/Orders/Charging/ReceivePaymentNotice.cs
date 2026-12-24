using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Payments;

namespace SipatOnline.Tenancy.Application.Orders.Charging;

/// <summary>A notice with the agreed secret settles the order of its charge; one without it is refused.</summary>
public sealed class ReceivePaymentNotice(IPaymentGateway gateway, IPaymentPulse pulse, IUseCase<SettlePaymentCommand, bool> settle)
    : IUseCase<ReceivePaymentNoticeCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(ReceivePaymentNoticeCommand command, CancellationToken cancellationToken)
    {
        if (!await gateway.IsAuthenticAsync(command.Token, cancellationToken)) return SiteOrderErrors.NoticeForged;
        await pulse.NoticedAsync(cancellationToken);
        return (await settle.HandleAsync(new SettlePaymentCommand(command.ChargeId), cancellationToken)).AsDone();
    }
}
