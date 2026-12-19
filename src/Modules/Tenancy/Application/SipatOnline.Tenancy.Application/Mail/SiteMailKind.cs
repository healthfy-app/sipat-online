namespace SipatOnline.Tenancy.Application.Mail;

/// <summary>The e-mails the site sends, by what happened. The number is kept in the database: a new one goes at the end.</summary>
public enum SiteMailKind
{
    /// <summary>To the buyer: the payment was confirmed, with the link to create the password.</summary>
    OrderPaid = 0,

    /// <summary>To SIPAT Online: there is a sale, with what the invoice needs.</summary>
    OrderSold = 1,

    /// <summary>To the buyer: the welcome, once the company's portal exists.</summary>
    PortalOpened = 2,

    /// <summary>To SIPAT Online: someone made a quote.</summary>
    QuoteRequested = 3,

    /// <summary>To who asked for the quote by e-mail: the quote itself, to forward to whoever approves.</summary>
    QuoteSent = 4,

    /// <summary>To a company of the operation's map: what an operator wrote to it.</summary>
    CompanyLetter = 5,

    /// <summary>To the buyer: the boleto, with the line to pay it.</summary>
    BoletoIssued = 6,

    /// <summary>To SIPAT Online: a company that did not wait for the payment asks to come in.</summary>
    EntryRequested = 7,

    /// <summary>To SIPAT Online: someone asked on the site to be a partner (a reseller) and waits for the approval.</summary>
    PartnerApplied = 8,

    /// <summary>To the partner's manager: SIPAT Online approved the partner, with the address of its portal.</summary>
    PartnerApproved = 9,

    /// <summary>To someone of a company who forgot the password: the link to choose a new one. Its subject is the account.</summary>
    PasswordReset = 10,
}
