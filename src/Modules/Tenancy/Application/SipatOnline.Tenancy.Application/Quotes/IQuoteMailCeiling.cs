namespace SipatOnline.Tenancy.Application.Quotes;

/// <summary>
/// How many e-mails a quote of the site may cause in a stretch of time. The door is open to anyone and the e-mails are
/// signed by SIPAT Online: nobody may send them by the thousand, or fill a mailbox with them. A quote past a ceiling is
/// kept all the same; only its e-mail stays behind.
/// </summary>
public interface IQuoteMailCeiling
{
    /// <summary>Takes one of the e-mails to visitors; false when that mailbox, or the site, has none left.</summary>
    bool TryTake(string mailbox);

    /// <summary>Takes one of the notices to SIPAT Online; false when this stretch has none left.</summary>
    bool TryTakeNotice();
}
