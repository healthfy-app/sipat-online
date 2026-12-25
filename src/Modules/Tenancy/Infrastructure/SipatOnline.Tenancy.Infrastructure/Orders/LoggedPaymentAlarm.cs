using Microsoft.Extensions.Logging;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Orders.Charging;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>The alarm as an error in the log, with the number of the order the operation finds it by, and never who bought.</summary>
public sealed partial class LoggedPaymentAlarm(ILogger<LoggedPaymentAlarm> logger) : IPaymentAlarm
{
    /// <summary>What was already told of each charge by this server; it forgets it when it starts again, and then tells it once more.</summary>
    private readonly HashSet<(string Charge, PaymentState State)> told = [];
    private readonly Lock door = new();

    public void Raise(SiteOrder order, GatewayPayment payment)
    {
        lock (door)
        {
            if (!told.Add((payment.Id, payment.State))) return;
        }

        if (payment.State == PaymentState.Returned) LogGivenBack(logger, order.Number);
        // the charge the order keeps was not paid a second time: the operation itself said it was paid, and given back
        else if (payment.Id == order.Charge?.Id) LogPaidAfterRefund(logger, order.Number);
        else LogPaidTwice(logger, order.Number, OrderWords.Way(payment.Method));
    }

    [LoggerMessage(Level = LogLevel.Error,
        Message = "O pedido {Number} do site foi pago duas vezes: a segunda cobrança, por {Method}, precisa ser devolvida no painel do Asaas.")]
    private static partial void LogPaidTwice(ILogger logger, string number, string method);

    [LoggerMessage(Level = LogLevel.Error,
        Message = "O banco confirmou agora o boleto do pedido {Number} do site, que está marcado como devolvido: confira se o dinheiro já voltou para o cliente antes de devolver.")]
    private static partial void LogPaidAfterRefund(ILogger logger, string number);

    [LoggerMessage(Level = LogLevel.Error,
        Message = "O banco devolveu a cobrança do pedido {Number} do site, que a operação marcou como pago. O pedido continua pago: confira se o dinheiro entrou por outro meio.")]
    private static partial void LogGivenBack(ILogger logger, string number);
}
