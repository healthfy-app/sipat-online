using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Learning;
using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Certificates.Archive;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Infrastructure.Certificates.Archive;

/// <summary>
/// The certificates of this instance: a round (<see cref="CertificateRound"/>) at start, one every few minutes and one as
/// soon as a certificate is issued. Two instances doing the same round issue each certificate once (the database keeps one
/// per person and training) and save the same PDF at the same key.
/// </summary>
public sealed class CertificateArchiveWorker(IServiceScopeFactory scopes, CertificateArchiveSignal signal,
    IOptions<CertificateArchiveOptions> options, ILogger<CertificateArchiveWorker> logger) : BackgroundService
{
    private readonly CertificateArchiveOptions pace = options.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Yield();
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<CertificateRound>().RunAsync(stoppingToken);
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
}
