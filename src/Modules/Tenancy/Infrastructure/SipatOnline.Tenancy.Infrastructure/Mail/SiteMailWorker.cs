using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Tenancy.Application.Mail;

namespace SipatOnline.Tenancy.Infrastructure.Mail;

/// <summary>Every few seconds, one round of the e-mails that are due. What a round does is <see cref="DeliverSiteMails"/>'s.</summary>
public sealed partial class SiteMailWorker(IServiceScopeFactory scopes, IOptions<SiteMailOptions> options, ILogger<SiteMailWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;
        var command = new DeliverSiteMailsCommand(settings.Batch, settings.Attempts, settings.Hold, settings.FirstRetry, settings.LongestRetry, settings.Shelf);
        using var timer = new PeriodicTimer(settings.Interval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var round = await scope.ServiceProvider.GetRequiredService<IUseCase<DeliverSiteMailsCommand, SiteMailRound>>().HandleAsync(command, stoppingToken);
                if (round.Value.Sent > 0) LogSent(logger, round.Value.Sent);
                if (round.Value.Failed > 0) LogFailed(logger, round.Value.Failed);
                foreach (var broken in round.Value.Broken) LogBroken(logger, broken.Kind, broken.Mail, broken.Error);
            }
            catch (Exception error) when (!stoppingToken.IsCancellationRequested)
            {
                // a database that is away for a moment must not end the worker, nor the API with it
                LogRoundFailed(logger, error);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "{Count} e-mails do site enviados.")]
    private static partial void LogSent(ILogger logger, int count);

    [LoggerMessage(Level = LogLevel.Warning, Message = "{Count} e-mails do site falharam nesta rodada e esperam outra tentativa; o motivo de cada um fica em tenancy.SiteMails.LastError.")]
    private static partial void LogFailed(ILogger logger, int count);

    [LoggerMessage(Level = LogLevel.Error, Message = "O e-mail {Kind} ({Mail}) do site não pôde ser escrito e espera outra tentativa.")]
    private static partial void LogBroken(ILogger logger, SiteMailKind kind, Guid mail, Exception error);

    [LoggerMessage(Level = LogLevel.Error, Message = "A rodada de e-mails do site falhou; o servidor tenta de novo.")]
    private static partial void LogRoundFailed(ILogger logger, Exception error);
}
