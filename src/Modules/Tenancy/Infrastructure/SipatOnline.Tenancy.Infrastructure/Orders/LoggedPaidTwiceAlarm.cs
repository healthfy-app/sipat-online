using Microsoft.Extensions.Logging;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Orders.Charging;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>The alarm as an error in the log, with the number of the order the operation finds it by, and never who bought.</summary>
public sealed partial class LoggedPaidTwiceAlarm(ILogger<LoggedPaidTwiceAlarm> logger) : IPaidTwiceAlarm
{
    /// <summary>The charges already told by this server; it forgets them when it starts again, and then tells them once more.</summary>
    private readonly HashSet<string> told = new(StringComparer.Ordinal);
    private readonly Lock door = new();

    public void Raise(SiteOrder order, GatewayPayment second)
    {
        lock (door)
        {
            if (!told.Add(second.Id)) return;
        }

        // the charge the order keeps was not paid a second time: the operation itself said it was paid, and given back
        if (second.Id == order.Charge?.Id) LogPaidAfterRefund(logger, order.Number);
        else LogPaidTwice(logger, order.Number, OrderWords.Way(second.Method));
    }

    [LoggerMessage(Level = LogLevel.Error,
        Message = "O pedido {Number} do site foi pago duas vezes: a segunda cobrança, por {Method}, precisa ser devolvida no painel do Asaas.")]
    private static partial void LogPaidTwice(ILogger logger, string number, string method);

    [LoggerMessage(Level = LogLevel.Error,
        Message = "O banco confirmou agora o boleto do pedido {Number} do site, que está marcado como devolvido: confira se o dinheiro já voltou para o cliente antes de devolver.")]
    private static partial void LogPaidAfterRefund(ILogger logger, string number);
}
