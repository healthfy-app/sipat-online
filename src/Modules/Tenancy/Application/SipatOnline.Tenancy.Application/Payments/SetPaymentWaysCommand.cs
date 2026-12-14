namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>The ways to pay the operation wants from now on, with its own password to confirm.</summary>
public sealed record SetPaymentWaysCommand(bool Pix, bool Boleto, bool Card, int DueInDays, string? Password)
{
    /// <summary>Without the password.</summary>
    public override string ToString() => nameof(SetPaymentWaysCommand);
}
