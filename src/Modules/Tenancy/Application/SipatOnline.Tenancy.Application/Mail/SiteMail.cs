namespace SipatOnline.Tenancy.Application.Mail;

/// <summary>An e-mail waiting to leave: which one, about which order or quote, since when and how many times it was tried.</summary>
public sealed record SiteMail(Guid Id, SiteMailKind Kind, Guid Reference, DateTimeOffset CreatedAt, int Attempts);
