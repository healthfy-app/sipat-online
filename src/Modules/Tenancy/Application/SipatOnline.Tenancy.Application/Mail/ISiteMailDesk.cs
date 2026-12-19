namespace SipatOnline.Tenancy.Application.Mail;

/// <summary>The addresses the e-mails are written with: who at SIPAT Online reads them, where the site is and how long the welcome waits.</summary>
public interface ISiteMailDesk
{
    /// <summary>Who at SIPAT Online gets the sales and the quotes: one address, or several separated by commas.</summary>
    string Operation { get; }

    /// <summary>Where a buyer's answer goes: the first of the operation's addresses.</summary>
    string Answers { get; }

    /// <summary>The hour written in an e-mail is Brasília's.</summary>
    TimeSpan ClockOffset { get; }

    /// <summary>Where a WhatsApp conversation opens, before the number.</summary>
    string ChatAddress { get; }

    /// <summary>The site itself.</summary>
    string Site { get; }

    /// <summary>The page of an order on the site, opened by its ticket.</summary>
    string OrderPage(string ticket);

    /// <summary>The operation's screen of the companies that ask to come in before they pay.</summary>
    string EntriesPage { get; }

    /// <summary>The checkout of the site with a plan and a number of people already chosen.</summary>
    string BuyPage(string plan, int people);

    /// <summary>The checkout of the site for another SIPAT of a company, opened by its renewal ticket.</summary>
    string RenewPage(string ticket);

    /// <summary>The checkout of the site for a new company of a partner, opened by its purchase ticket.</summary>
    string PartnerPage(string ticket);

    /// <summary>
    /// How long the welcome waits after the portal is created: the certificate of a new address takes a few minutes, and
    /// the link of the e-mail must open.
    /// </summary>
    TimeSpan WelcomeAfter { get; }
}
