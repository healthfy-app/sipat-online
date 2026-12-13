namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>The gateway's answer for a card: what became of it and, when it was refused, why.</summary>
public sealed record CardAnswer(CardOutcome Outcome, CardRefusal? Refusal = null)
{
    public static CardAnswer Paid { get; } = new(CardOutcome.Paid);

    public static CardAnswer Unknown { get; } = new(CardOutcome.Unknown);

    public static CardAnswer Refused(CardRefusal why) => new(CardOutcome.Refused, why);
}
