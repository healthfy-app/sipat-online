using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;
using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Infrastructure.Quotes;

namespace SipatOnline.Tenancy.Infrastructure.Mail;

/// <summary>Hands an e-mail to the SMTP server of SIPAT Online (<see cref="QuoteMailOptions"/>), sealed by <see cref="MailEnvelope"/>.</summary>
public sealed class SmtpSiteMailPost(IOptions<QuoteMailOptions> options, MailEnvelope envelope) : ISiteMailPost
{
    private const string Sender = "SIPAT Online";

    public bool IsOn => options.Value.IsOn;

    public async Task SendAsync(Guid id, MailLetter letter, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        try
        {
            var from = new MailAddress(string.IsNullOrWhiteSpace(settings.From) ? settings.User : settings.From, Sender);
            using var message = envelope.Seal(id, from, letter);
            using var client = new SmtpClient(settings.Host, settings.Port)
            {
                EnableSsl = true,
                DeliveryMethod = SmtpDeliveryMethod.Network,
                Credentials = string.IsNullOrWhiteSpace(settings.User) ? null : new NetworkCredential(settings.User, settings.Password),
            };
            // the client's own timeout is not for this call: a server that goes silent would hold every e-mail of the site
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            limit.CancelAfter(settings.Timeout);
            await client.SendMailAsync(message, limit.Token);
        }
        catch (Exception error) when (!cancellationToken.IsCancellationRequested && IsFailure(error))
        {
            // the server's own words are in the inner error: "Failure sending mail." alone tells nothing
            throw new MailPostException(error.InnerException is { } cause ? $"{error.Message} {cause.Message}" : error.Message, error);
        }
    }

    /// <summary>What a mail server that fails, or an address it cannot read, throws: worth another try.</summary>
    private static bool IsFailure(Exception error) =>
        error is SmtpException or InvalidOperationException or IOException or TimeoutException or OperationCanceledException or FormatException;
}
