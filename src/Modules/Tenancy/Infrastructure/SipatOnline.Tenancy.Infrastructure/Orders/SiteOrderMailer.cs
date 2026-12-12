using System.Net.Mail;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Infrastructure.Persistence;
using SipatOnline.Tenancy.Infrastructure.Quotes;

namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>
/// Sends the e-mails of each paid order: the link to the buyer first, then the sale to SIPAT Online. With no mail server or no
/// site address there is nothing to do, and nothing is lost: the orders wait, and the buyer's own page also leads to the
/// password.
/// </summary>
public sealed partial class SiteOrderMailer(IServiceScopeFactory scopes, SiteMailClient mail, ISiteOrderTickets tickets, IOptions<QuoteMailOptions> server,
    IOptions<SiteOrderMailOptions> options, ILogger<SiteOrderMailer> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;
        if (!server.Value.IsOn || string.IsNullOrWhiteSpace(settings.SiteUrl)) return;

        using var timer = new PeriodicTimer(settings.Interval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await SendDueAsync(settings, stoppingToken);
            }
            catch (Exception error) when (!stoppingToken.IsCancellationRequested)
            {
                // a database that is away for a moment must not end the mailer, nor the API with it
                LogRoundFailed(logger, error);
            }
        }
    }

    private async Task SendDueAsync(SiteOrderMailOptions settings, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var mailbox = scope.ServiceProvider.GetRequiredService<SiteOrderMailbox>();
        foreach (var order in await mailbox.TakeDueAsync(settings.RetryAfter, settings.Attempts, cancellationToken))
        {
            try
            {
                await mail.SendAsync(order.Buyer.Email, new MailAddress(server.Value.To.Split(',')[0].Trim()), SiteOrderMailText.AccessSubject(order),
                    SiteOrderMailText.AccessBody(order, settings.SiteUrl, tickets.Issue(order.Id)), cancellationToken);
                await mail.SendAsync(server.Value.To, new MailAddress(order.Buyer.Email, order.Buyer.Name), SiteOrderMailText.SaleSubject(order),
                    SiteOrderMailText.SaleBody(order), cancellationToken);
                await mailbox.DoneAsync(order.Id, cancellationToken);
                LogSent(logger, order.Number);
            }
            catch (Exception error) when (!cancellationToken.IsCancellationRequested)
            {
                // whatever went wrong with this one, the others still leave
                LogFailed(logger, error, order.Number);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "E-mails do pedido {Number} enviados.")]
    private static partial void LogSent(ILogger logger, string number);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Os e-mails do pedido {Number} não saíram; o servidor tenta de novo.")]
    private static partial void LogFailed(ILogger logger, Exception error, string number);

    [LoggerMessage(Level = LogLevel.Error, Message = "Não foi possível procurar os pedidos pagos do site.")]
    private static partial void LogRoundFailed(ILogger logger, Exception error);
}
