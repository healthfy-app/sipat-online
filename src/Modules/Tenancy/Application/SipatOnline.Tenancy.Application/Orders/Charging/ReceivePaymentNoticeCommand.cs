namespace SipatOnline.Tenancy.Application.Orders.Charging;

/// <summary>A notice of the gateway: the secret it came with and the charge it is about.</summary>
public sealed record ReceivePaymentNoticeCommand(string? Token, string? ChargeId)
{
    /// <summary>Without the secret.</summary>
    public override string ToString() => $"{nameof(ReceivePaymentNoticeCommand)} ({ChargeId})";
}
