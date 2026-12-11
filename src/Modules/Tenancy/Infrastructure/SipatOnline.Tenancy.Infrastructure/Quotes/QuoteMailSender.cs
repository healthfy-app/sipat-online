using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SipatOnline.Tenancy.Application.Quotes;

namespace SipatOnline.Tenancy.Infrastructure.Quotes;

/// <summary>
/// Sends the e-mail of each quote in <see cref="QuoteMailQueue"/> to SIPAT Online, with the reply going to who asked.
/// A server that fails is tried again a few times; after that the log says so, and the quote is still on the operation's
/// list. With the e-mail off (<see cref="QuoteMailOptions.IsOn"/>) the queue is only emptied.
/// </summary>
public sealed partial class QuoteMailSender(QuoteMailQueue queue, IOptions<QuoteMailOptions> options, ILogger<QuoteMailSender> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var request in queue.Reader.ReadAllAsync(stoppingToken))
        {
            var settings = options.Value;
            if (!settings.IsOn)
            {
                LogMailOff(logger, request.Number);
                continue;
            }

            for (var attempt = 1; attempt <= Math.Max(1, settings.Attempts); attempt++)
            {
                try
                {
                    await SendAsync(request, settings, stoppingToken);
                    LogSent(logger, request.Number);
                    break;
                }
                catch (Exception error) when (error is SmtpException or InvalidOperationException or IOException or TimeoutException or OperationCanceledException
                    && !stoppingToken.IsCancellationRequested)
                {
                    LogFailed(logger, error, request.Number, attempt);
                    if (attempt < settings.Attempts) await Task.Delay(settings.RetryDelay, stoppingToken);
                }
            }
        }
    }

    private static async Task SendAsync(QuoteRequest request, QuoteMailOptions settings, CancellationToken cancellationToken)
    {
        using var message = new MailMessage
        {
            From = new MailAddress(string.IsNullOrWhiteSpace(settings.From) ? settings.User : settings.From, "SIPAT Online"),
            Subject = QuoteMailText.Subject(request),
            Body = QuoteMailText.Body(request, settings.ClockOffset),
            IsBodyHtml = false,
        };
        message.To.Add(settings.To);
        message.ReplyToList.Add(new MailAddress(request.Email, request.Name));

        using var client = new SmtpClient(settings.Host, settings.Port)
        {
            EnableSsl = true,
            DeliveryMethod = SmtpDeliveryMethod.Network,
            Timeout = (int)settings.Timeout.TotalMilliseconds,
            Credentials = string.IsNullOrWhiteSpace(settings.User) ? null : new NetworkCredential(settings.User, settings.Password),
        };
        await client.SendMailAsync(message, cancellationToken);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Orçamento {Number} registrado; o e-mail para a SIPAT Online está desligado (SipatOnline:QuoteMail).")]
    private static partial void LogMailOff(ILogger logger, string number);

    [LoggerMessage(Level = LogLevel.Information, Message = "E-mail do orçamento {Number} enviado à SIPAT Online.")]
    private static partial void LogSent(ILogger logger, string number);

    [LoggerMessage(Level = LogLevel.Warning, Message = "O e-mail do orçamento {Number} não saiu (tentativa {Attempt}).")]
    private static partial void LogFailed(ILogger logger, Exception error, string number, int attempt);
}
