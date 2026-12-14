namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>
/// The account of the boletos as the operation typed it, with its own password to confirm. Without credentials, only the days
/// to fall due change: the account that is there stays.
/// </summary>
public sealed record TurnBoletoOnCommand(string? ClientId, string? ClientSecret, int DueInDays, string? Password)
{
    /// <summary>Without the credentials and the password.</summary>
    public override string ToString() => $"{nameof(TurnBoletoOnCommand)} (due in: {DueInDays} days)";
}
