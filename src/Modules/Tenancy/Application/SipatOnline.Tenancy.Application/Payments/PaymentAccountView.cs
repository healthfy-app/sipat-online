namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>What the operation sees of the account: never a secret, only the end of an id or of a token, to tell one from another.</summary>
public sealed record PaymentAccountView(bool CanKeep, bool Connected, bool Test, string? ClientIdEnd, DateTimeOffset? ConnectedAt,
    PaymentPulse? Pulse = null, CardTermsView? Card = null)
{
    private const int Shown = 4;

    public static PaymentAccountView Of(bool canKeep, PaymentAccount? account, PaymentPulse? pulse = null) => account is null
        ? new PaymentAccountView(canKeep, false, false, null, null)
        : new PaymentAccountView(canKeep, true, account.IsTest, End(account.ClientId), account.ConnectedAt, pulse,
            account.Card is { } card ? new CardTermsView(card.Merchant, End(card.Token), card.Installments) : null);

    private static string End(string text) => text[^Math.Min(Shown, text.Length)..];
}
