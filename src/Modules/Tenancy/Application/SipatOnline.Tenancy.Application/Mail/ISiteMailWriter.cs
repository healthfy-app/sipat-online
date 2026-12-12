namespace SipatOnline.Tenancy.Application.Mail;

/// <summary>
/// Writes one kind of e-mail from the order or the quote it is about, as it is now. Null when there is nothing to say any
/// more: the money went back, or the next e-mail already says it.
/// </summary>
public interface ISiteMailWriter
{
    SiteMailKind Kind { get; }

    Task<MailLetter?> WriteAsync(Guid reference, CancellationToken cancellationToken);
}
