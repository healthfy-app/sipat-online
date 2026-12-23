using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Conversion;

/// <summary>
/// Keeps a claimed job owned while it converts: every <see cref="ConversionSettings.RenewEvery"/> it pushes the end of its
/// lease forward. When the job is no longer this instance's, <see cref="Lost"/> is cancelled and the conversion must stop
/// and write nothing.
/// </summary>
public sealed class ConversionLease : IAsyncDisposable
{
    private readonly CancellationTokenSource lost = new();
    private readonly CancellationTokenSource stopping = new();
    private readonly Guid jobId;
    private readonly ILeaseRenewal renewal;
    private readonly ConversionSettings settings;
    private readonly ILeaseLog log;
    private readonly TimeProvider clock;
    private Task renewing = Task.CompletedTask;

    private ConversionLease(Guid jobId, ILeaseRenewal renewal, ConversionSettings settings, ILeaseLog log, TimeProvider clock)
    {
        this.jobId = jobId;
        this.renewal = renewal;
        this.settings = settings;
        this.log = log;
        this.clock = clock;
    }

    /// <summary>Cancelled once another worker owns the job, or the lease could not be renewed before it expired.</summary>
    public CancellationToken Lost => lost.Token;

    public bool IsLost => lost.IsCancellationRequested;

    /// <summary>Starts renewing the lease of a job this instance has just claimed.</summary>
    public static ConversionLease Start(Guid jobId, ILeaseRenewal renewal, ConversionSettings settings, ILeaseLog log, TimeProvider clock)
    {
        var lease = new ConversionLease(jobId, renewal, settings, log, clock);
        lease.renewing = Task.Run(lease.RenewAsync);
        return lease;
    }

    public async ValueTask DisposeAsync()
    {
        await stopping.CancelAsync();
        await renewing;
        stopping.Dispose();
        lost.Dispose();
    }

    private async Task RenewAsync()
    {
        // The claim set it moments ago; an estimate is enough to decide when failed renewals mean it is gone.
        var owned = clock.GetUtcNow() + settings.Lease;
        using var timer = new PeriodicTimer(settings.RenewEvery, clock);
        try
        {
            while (await timer.WaitForNextTickAsync(stopping.Token))
            {
                var next = clock.GetUtcNow() + settings.Lease;
                try
                {
                    if (!await RenewOnceAsync(next))
                    {
                        log.NoLongerOwned(jobId);
                        await lost.CancelAsync();
                        return;
                    }

                    owned = next;
                }
                catch (Exception exception) when (!stopping.IsCancellationRequested)
                {
                    if (clock.GetUtcNow() >= owned)
                    {
                        log.Expired(jobId, exception);
                        await lost.CancelAsync();
                        return;
                    }

                    log.NotRenewed(jobId, exception);
                }
            }
        }
        catch (Exception) when (stopping.IsCancellationRequested)
        {
            // The conversion ended; whatever the cut-short renewal threw no longer matters.
        }
    }

    private async Task<bool> RenewOnceAsync(DateTimeOffset until)
    {
        // A hung database call must not outlive the next tick.
        using var attempt = CancellationTokenSource.CreateLinkedTokenSource(stopping.Token);
        attempt.CancelAfter(settings.RenewEvery);
        return await renewal.RenewAsync(jobId, until, attempt.Token);
    }
}
