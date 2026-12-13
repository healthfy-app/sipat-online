using Microsoft.Extensions.Logging;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>The alarm as an error in the log, with the number of the order the operation finds it by, and never who bought.</summary>
public sealed partial class LoggedPaidTwiceAlarm(ILogger<LoggedPaidTwiceAlarm> logger) : IPaidTwiceAlarm
{
    public void Raise(SiteOrder order, GatewayPayment second) => LogPaidTwice(logger, order.Number, second.IsPix ? "Pix" : "cartão");

    [LoggerMessage(Level = LogLevel.Error,
        Message = "O pedido {Number} do site foi pago duas vezes: a segunda cobrança, por {Method}, precisa ser devolvida no painel do PicPay.")]
    private static partial void LogPaidTwice(ILogger logger, string number, string method);
}
