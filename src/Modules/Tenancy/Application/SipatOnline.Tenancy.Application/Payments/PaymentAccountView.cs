namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>What the operation sees of the account: never a secret, only the end of the id, to tell one from another.</summary>
public sealed record PaymentAccountView(bool CanKeep, bool Connected, bool Test, string? ClientIdEnd, DateTimeOffset? ConnectedAt,
    PaymentPulse? Pulse = null)
{
    private const int Shown = 4;

    public static PaymentAccountView Of(bool canKeep, PaymentAccount? account, PaymentPulse? pulse = null) => account is null
        ? new PaymentAccountView(canKeep, false, false, null, null)
        : new PaymentAccountView(canKeep, true, account.IsTest, account.ClientId[^Math.Min(Shown, account.ClientId.Length)..], account.ConnectedAt,
            pulse);
}
