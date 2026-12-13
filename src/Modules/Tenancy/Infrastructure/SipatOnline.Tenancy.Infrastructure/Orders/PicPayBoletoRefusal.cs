namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>Why PicPay refused something about a boleto.</summary>
internal sealed record PicPayBoletoRefusal(string? Type, string? Detail)
{
    /// <summary>Asked to take back a boleto that is already on its way out: what was asked is being done.</summary>
    public bool IsAlreadyLeaving => Detail?.Contains("cancellation process", StringComparison.OrdinalIgnoreCase) is true;
}
