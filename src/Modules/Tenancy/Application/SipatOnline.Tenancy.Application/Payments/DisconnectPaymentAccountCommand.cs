namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>The site stops charging; the operator's password confirms it.</summary>
public sealed record DisconnectPaymentAccountCommand(string? Password)
{
    public override string ToString() => nameof(DisconnectPaymentAccountCommand);
}
