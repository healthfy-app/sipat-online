using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;

namespace SipatOnline.Tenancy.Infrastructure.Quotes;

/// <summary>Hands one plain-text e-mail to the SMTP server of SIPAT Online (<see cref="QuoteMailOptions"/>).</summary>
public sealed class SiteMailClient(IOptions<QuoteMailOptions> options)
{
    /// <summary>What a mail server that fails throws: worth another try.</summary>
    public static bool IsFailure(Exception error) =>
        error is SmtpException or InvalidOperationException or IOException or TimeoutException or OperationCanceledException;

    public async Task SendAsync(string to, MailAddress replyTo, string subject, string body, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        using var message = new MailMessage
        {
            From = new MailAddress(string.IsNullOrWhiteSpace(settings.From) ? settings.User : settings.From, "SIPAT Online"),
            Subject = subject,
            Body = body,
            IsBodyHtml = false,
        };
        message.To.Add(to);
        message.ReplyToList.Add(replyTo);

        using var client = new SmtpClient(settings.Host, settings.Port)
        {
            EnableSsl = true,
            DeliveryMethod = SmtpDeliveryMethod.Network,
            Timeout = (int)settings.Timeout.TotalMilliseconds,
            Credentials = string.IsNullOrWhiteSpace(settings.User) ? null : new NetworkCredential(settings.User, settings.Password),
        };
        await client.SendMailAsync(message, cancellationToken);
    }
}
