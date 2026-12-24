using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Tenancy.Application.Orders.Boletos;
using SipatOnline.Tenancy.Application.Orders.Charging;

namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>
/// The rounds over the orders still waiting: every few minutes over the Pix and the cards, and at their own, slower pace over
/// the boletos. What a round does is <see cref="SettleWaitingOrders"/>'s and <see cref="SettleWaitingBoletos"/>'s.
/// </summary>
public sealed partial class SiteOrderWatch(IServiceScopeFactory scopes, IOptions<AsaasOptions> options, ILogger<SiteOrderWatch> logger) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var terms = options.Value;
        return Task.WhenAll(
            GoRoundAsync(new SettleWaitingOrdersCommand(terms.WatchWindow, terms.WatchBatch), terms.WatchEvery, stoppingToken),
            GoRoundAsync(new SettleWaitingBoletosCommand(terms.BoletoWatchWindow, terms.WatchBatch), terms.BoletoWatchEvery, stoppingToken));
    }

    private async Task GoRoundAsync<TCommand>(TCommand command, TimeSpan every, CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(every);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<IUseCase<TCommand, int>>().HandleAsync(command, stoppingToken);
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
