namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>The site stops taking cards; the operator's password confirms it.</summary>
public sealed record TurnCardOffCommand(string? Password)
{
    public override string ToString() => nameof(TurnCardOffCommand);
}
