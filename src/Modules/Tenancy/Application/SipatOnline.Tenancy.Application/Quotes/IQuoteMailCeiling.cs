namespace SipatOnline.Tenancy.Application.Quotes;

/// <summary>
/// How many quotes leave by e-mail in a stretch of time: by the whole site, and to one address. The door is open to anyone
/// and the e-mail is signed by SIPAT Online: nobody may send them by the thousand, or fill somebody else's mailbox with them.
/// </summary>
public interface IQuoteMailCeiling
{
    /// <summary>Takes one out of the stretch for the address the quote goes to; false when that address, or the site, has none left.</summary>
    bool TryTake(string recipient);
}
