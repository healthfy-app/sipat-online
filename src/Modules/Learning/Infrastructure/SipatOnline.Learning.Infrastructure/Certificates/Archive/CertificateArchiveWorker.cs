using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SipatOnline.Learning.Application.Certificates;

namespace SipatOnline.Learning.Infrastructure.Certificates.Archive;

/// <summary>
/// The certificates of this instance: a round at start, one every few minutes and one as soon as a certificate is issued.
/// Each round issues the certificates of whoever concluded a training, then saves and moves the PDFs. Two instances doing
/// the same round issue each certificate once (the database keeps one per person and training) and save the same PDF at the same key.
/// </summary>
public sealed class CertificateArchiveWorker(IServiceScopeFactory scopes, CertificateArchiveSignal signal, ICertificateArchive archive,
    IOptions<CertificateArchiveOptions> options, ILogger<CertificateArchiveWorker> logger) : BackgroundService
{
    private readonly CertificateArchiveOptions pace = options.Value;

    /// <summary>When the place of every certificate was last checked: at start, and then once in a while.</summary>
    private long? lastFullSweep;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Yield();
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RoundAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                // usually the database is out of reach, or not migrated yet while the API starts: tried again later
                logger.LogWarning(exception, "The certificate archive could not read the certificates");
            }

            try
            {
                // a pause first, so a busy day of issued certificates does not run the rounds back to back; a signal
                // given during it is kept and starts the next round right after
                await Task.Delay(pace.Pause, stoppingToken);
                await signal.WaitAsync(pace.Interval - pace.Pause, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
        }
    }

    private async Task RoundAsync(CancellationToken stoppingToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        // first the certificates of whoever concluded since the last round, so they go to the archive in this one
        var issued = await scope.ServiceProvider.GetRequiredService<CertificateAutoIssuer>().IssuePendingAsync(stoppingToken);
        if (issued > 0) logger.LogInformation("{Count} certificates issued to people who concluded their training", issued);
        if (!archive.IsAvailable) return;

        var everyCertificate = lastFullSweep is not { } last || Stopwatch.GetElapsedTime(last) >= pace.FullSweep;
        var count = await scope.ServiceProvider.GetRequiredService<CertificateArchiver>().ArchiveAsync(everyCertificate, stoppingToken);
        if (everyCertificate) lastFullSweep = Stopwatch.GetTimestamp();
        if (count > 0) logger.LogInformation("{Count} certificates saved or moved in the archive", count);
    }
}
