using System.Net.Mail;
using System.Net.Sockets;
using MailKit;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Configuration;
using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Infrastructure.Quotes;
using SmtpClient = MailKit.Net.Smtp.SmtpClient;

namespace SipatOnline.Tenancy.Infrastructure.Mail;

/// <summary>Hands an e-mail to the SMTP server of SIPAT Online (<see cref="QuoteMailOptions"/>), sealed by <see cref="MailEnvelope"/>.</summary>
public sealed class SmtpSiteMailPost(IOptions<QuoteMailOptions> options, IOptions<TenantRuntimeOptions> tenant, MailEnvelope envelope) : ISiteMailPost
{
    private const string Sender = "SIPAT Online";

    public bool IsOn => options.Value.IsOn;

    public async Task SendAsync(Guid id, MailLetter letter, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        try
        {
            var from = new MailAddress(string.IsNullOrWhiteSpace(settings.From) ? settings.User : settings.From, Sender);
            using var sealedMail = envelope.Seal(id, from, letter);
            using var message = MimeMessage.CreateFromMailMessage(sealedMail);
            // a server that goes silent would hold every e-mail of the site
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            limit.CancelAfter(settings.Timeout);
            using var client = new SmtpClient();
            // who is calling, in the server's first question: the name of the machine, which .NET's own client always gives, is
            // in a container a code without a domain, and the server refused every e-mail for it ("Invalid HELO name")
            client.LocalDomain = tenant.Value.PlatformHost.Trim().TrimEnd('.');
            await client.ConnectAsync(settings.Host, settings.Port, SecureSocketOptions.StartTls, limit.Token);
            if (!string.IsNullOrWhiteSpace(settings.User)) await client.AuthenticateAsync(settings.User, settings.Password, limit.Token);
            await client.SendAsync(message, limit.Token);
            // the server has the e-mail: a goodbye that fails would send it a second time
            client.Disconnect(false, CancellationToken.None);
        }
        catch (Exception error) when (!cancellationToken.IsCancellationRequested && IsFailure(error))
        {
            // the server's own words may be in the inner error
            throw new MailPostException(error.InnerException is { } cause ? $"{error.Message} {cause.Message}" : error.Message, error);
        }
    }

    /// <summary>What a mail server that fails, or an address it cannot read, throws: worth another try.</summary>
    private static bool IsFailure(Exception error) =>
        error is CommandException or ProtocolException or AuthenticationException or SslHandshakeException or SocketException or NotSupportedException
            or InvalidOperationException or IOException or TimeoutException or OperationCanceledException or FormatException;
}
