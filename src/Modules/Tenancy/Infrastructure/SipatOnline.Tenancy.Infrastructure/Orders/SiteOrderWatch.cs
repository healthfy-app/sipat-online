using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>Every few minutes, one round over the orders still waiting. What a round does is <see cref="SettleWaitingOrders"/>'s.</summary>
public sealed partial class SiteOrderWatch(IServiceScopeFactory scopes, IOptions<PicPayOptions> options, ILogger<SiteOrderWatch> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var command = new SettleWaitingOrdersCommand(options.Value.WatchWindow, options.Value.WatchBatch);
        using var timer = new PeriodicTimer(options.Value.WatchEvery);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<IUseCase<SettleWaitingOrdersCommand, int>>().HandleAsync(command, stoppingToken);
            }
            catch (Exception error) when (!stoppingToken.IsCancellationRequested)
            {
                // a database that is away for a moment must not end the watch, nor the API with it
                LogRoundFailed(logger, error);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "A conferência dos pedidos do site que esperam pagamento falhou; o servidor tenta de novo.")]
    private static partial void LogRoundFailed(ILogger logger, Exception error);
}
