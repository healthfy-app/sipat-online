namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>What the operation sees of the account of the boletos: never a secret, only the end of its id, to tell one from another.</summary>
public sealed record BoletoAccountView(bool CanKeep, bool Connected, string? ClientIdEnd, int? DueInDays, DateTimeOffset? ConnectedAt,
    PaymentPulse? Pulse = null)
{
    private const int Shown = 4;

    public static BoletoAccountView Of(bool canKeep, BoletoAccount? account, PaymentPulse? pulse = null) => account is null
        ? new BoletoAccountView(canKeep, false, null, null, null)
        : new BoletoAccountView(canKeep, true, account.ClientId[^Math.Min(Shown, account.ClientId.Length)..], account.DueInDays, account.ConnectedAt, pulse);
}
