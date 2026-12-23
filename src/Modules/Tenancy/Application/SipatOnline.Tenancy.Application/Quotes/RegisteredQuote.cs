namespace SipatOnline.Tenancy.Application.Quotes;

/// <summary>A quote the site kept. <paramref name="Emailed"/> says whether its e-mail to the visitor was asked of the mail queue.</summary>
public sealed record RegisteredQuote(Guid Id, bool Emailed);
