namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>What became of a card that was sent to the gateway.</summary>
public enum CardOutcome
{
    /// <summary>The gateway says it charged the card. The order is paid only when the gateway, asked again, confirms it.</summary>
    Paid,

    /// <summary>Nothing was charged, and nothing will be under this charge: the buyer may try again.</summary>
    Refused,

    /// <summary>No answer, or one still to come: the card may yet be charged, so the order waits and nothing else is charged.</summary>
    Unknown,
}
