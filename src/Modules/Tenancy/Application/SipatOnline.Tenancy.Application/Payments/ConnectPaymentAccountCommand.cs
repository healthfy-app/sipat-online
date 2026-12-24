using SipatOnline.Tenancy.Domain.Payments;

namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>The key as the operation pasted it and the ways to pay it wants, with its own password to confirm.</summary>
public sealed record ConnectPaymentAccountCommand(string? ApiKey, bool Pix, bool Boleto, bool Card, int DueInDays, string? Password)
{
    /// <summary>Without the secrets, as <see cref="PaymentAccount"/>.</summary>
    public override string ToString() => nameof(ConnectPaymentAccountCommand);
}
