namespace SipatOnline.Tenancy.Application.Mail;

/// <summary>An e-mail the server could not write or hand over for a reason that is ours, not of the mail server: the whole error is for the log.</summary>
public sealed record BrokenSiteMail(Guid Mail, SiteMailKind Kind, Exception Error);
