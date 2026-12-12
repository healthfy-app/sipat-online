namespace SipatOnline.Tenancy.Application.Mail;

/// <summary>Hands an e-mail to the mail server. A server that does not take it throws <see cref="MailPostException"/>.</summary>
public interface ISiteMailPost
{
    /// <summary>Whether there is a mail server and somebody at SIPAT Online to write to; without them the e-mails wait.</summary>
    bool IsOn { get; }

    /// <summary>The id travels with the e-mail, so whoever receives the same one twice can tell.</summary>
    Task SendAsync(Guid id, MailLetter letter, CancellationToken cancellationToken);
}
