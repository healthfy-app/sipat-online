using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Orders.Charging;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Tenancy.Application.Orders.Boletos;

/// <summary>
/// The buyer saves the boleto to print it or to send it on. The gateway only gives the file to the account itself, so it
/// comes through here; and only while the order waits for that boleto.
/// </summary>
public sealed class GetBoletoFile(ISiteOrderStore orders, ISiteOrderTickets tickets, IBoletoGateway boletos) : IUseCase<GetBoletoFileQuery, BoletoFile>
{
    public async Task<Result<BoletoFile>> HandleAsync(GetBoletoFileQuery query, CancellationToken cancellationToken)
    {
        if (tickets.Read(query.Ticket) is not { } id ||
            await orders.FindAsync(id, cancellationToken) is not { Status: SiteOrderStatus.Pending, Charge: { Boleto: not null } charge } order)
        {
            return Result<BoletoFile>.Failure(SiteOrderErrors.NotFound);
        }

        try
        {
            return await boletos.FileAsync(charge.Id, cancellationToken) is { Length: > 0 } file
                ? Result<BoletoFile>.Success(new BoletoFile($"boleto-{order.Number}.pdf", file))
                : Result<BoletoFile>.Failure(BoletoErrors.NoFile);
        }
        catch (PaymentGatewayException)
        {
            return Result<BoletoFile>.Failure(BoletoErrors.NoFile);
        }
    }
}
