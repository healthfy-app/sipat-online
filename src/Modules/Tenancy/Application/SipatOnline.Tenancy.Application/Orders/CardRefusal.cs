namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// Why a card was not charged, in the few answers a buyer can do something about. What the bank said word for word stays
/// with the gateway.
/// </summary>
public enum CardRefusal
{
    /// <summary>The bank said no, and not why.</summary>
    Declined,

    /// <summary>The number, the date or the code is not the card's.</summary>
    WrongData,

    /// <summary>The bank wants to hear from the cardholder.</summary>
    CallBank,

    /// <summary>The bank did not answer.</summary>
    BankAway,

    /// <summary>This card will not pay this purchase, however many times it is tried.</summary>
    NeverThisCard,

    /// <summary>The gateway did not take the request: the token ran out, or the account does not take cards.</summary>
    NotTaken,
}
