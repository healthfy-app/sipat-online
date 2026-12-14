namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>The site stops issuing boletos, at the word of the operation and with its password to confirm.</summary>
public sealed record TurnBoletoOffCommand(string? Password)
{
    /// <summary>Without the password.</summary>
    public override string ToString() => nameof(TurnBoletoOffCommand);
}
