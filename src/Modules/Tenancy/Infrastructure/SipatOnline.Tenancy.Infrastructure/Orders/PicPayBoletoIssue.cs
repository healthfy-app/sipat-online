using System.Text.Json.Serialization;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>What PicPay is asked for a boleto. Without interest or a fine: paid late, it is worth what it always was.</summary>
internal sealed record PicPayBoletoIssue([property: JsonPropertyName("client")] PicPayBoletoPayer Payer, decimal Value, DateOnly DueDate, int ReceiptLimitDays,
    string Description, string ExternalId)
{
    public static PicPayBoletoIssue Of(SiteOrder order, string own, DateOnly dueOn, int graceDays) => new(PicPayBoletoPayer.Of(order.Buyer), order.Value, dueOn,
        graceDays, $"SIPAT Online, plano {order.Plan}, pedido {order.Number}", own);
}
