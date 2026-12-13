namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>The terms of the card as the operation typed them, with its own password to confirm.</summary>
public sealed record TurnCardOnCommand(string? Merchant, string? Token, int Installments, string? Password)
{
    /// <summary>Without the token and the password.</summary>
    public override string ToString() => $"{nameof(TurnCardOnCommand)} ({Installments}x)";
}
