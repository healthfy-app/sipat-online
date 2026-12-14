namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>
/// The account that issues the boletos: the gateway sells them as a product apart, with credentials of their own. How many
/// days each boleto has to fall due is the operation's to say. There is no test environment: every boleto is a real one.
/// </summary>
public sealed record BoletoAccount(string ClientId, string ClientSecret, int DueInDays, DateTimeOffset ConnectedAt)
{
    public const int FewestDays = 1;
    public const int MostDays = 30;

    public static bool IsTerm(int days) => days is >= FewestDays and <= MostDays;

    /// <summary>Without the secrets: a record writes every field, and this one may end up in a log.</summary>
    public override string ToString() => $"{nameof(BoletoAccount)} (due in: {DueInDays} days, connected: {ConnectedAt:O})";
}
