namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>The credentials as the operation typed them, with its own password to confirm.</summary>
public sealed record ConnectPaymentAccountCommand(string? ClientId, string? ClientSecret, string? NoticeToken, bool Test, string? Password)
{
    /// <summary>Without the secrets, as <see cref="PaymentAccount"/>.</summary>
    public override string ToString() => $"{nameof(ConnectPaymentAccountCommand)} (test: {Test})";
}
