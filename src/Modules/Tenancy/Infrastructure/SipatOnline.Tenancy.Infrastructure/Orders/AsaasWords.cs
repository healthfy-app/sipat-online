using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>What is written on a charge at Asaas, and what the log says of what it answers.</summary>
internal static class AsaasWords
{
    public const string NoReason = "sem motivo legível";

    /// <summary>What the buyer reads on the charge.</summary>
    public static string Charge(SiteOrder order) => $"SIPAT Online: plano {order.Plan}, até {order.People} pessoas. Pedido {order.Number}.";
}
