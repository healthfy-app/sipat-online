using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Infrastructure.Retention;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Platform;

/// <summary>What is past its time goes away, whatever happens to the others. Needs no database.</summary>
public sealed class RetentionTests
{
    [Fact]
    public async Task Everything_a_module_keeps_for_a_time_only_is_in_the_round()
    {
        await using var factory = new SipatOnlineApiFactory();
        using var scope = factory.Services.CreateScope();

        Assert.Equal(
            ["chat messages", "help requests", "playback sessions", "signup requests", "video comments"],
            scope.ServiceProvider.GetServices<IRetention>().Select(retention => retention.Subject).Order());
    }

    [Fact]
    public async Task One_that_fails_holds_no_other_and_the_next_round_comes_sooner()
    {
        var (broken, whole) = (new Kept(fails: true), new Kept(fails: false));
        await using var services = new ServiceCollection().AddSingleton<IRetention>(broken).AddSingleton<IRetention>(whole).BuildServiceProvider();
        using var worker = new RetentionWorker(services.GetRequiredService<IServiceScopeFactory>(),
            new RetentionOptions { Every = TimeSpan.FromDays(1), RetryAfter = TimeSpan.FromMilliseconds(1) },
            TimeProvider.System, NullLogger<RetentionWorker>.Instance);

        await worker.StartAsync(default);
        // a second round of the healthy one is only there because the broken one asked for it: whole, it would be tomorrow
        await whole.Twice.WaitAsync(TimeSpan.FromSeconds(30));
        await worker.StopAsync(default);
    }

    private sealed class Kept(bool fails) : IRetention
    {
        private readonly TaskCompletionSource twice = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int rounds;

        public Task Twice => twice.Task;

        public string Subject => "test rows";

        public Task<int> PurgeAsync(DateTimeOffset now, CancellationToken cancellationToken)
        {
            if (Interlocked.Increment(ref rounds) == 2) twice.TrySetResult();
            return fails ? Task.FromException<int>(new InvalidOperationException("The database is out of reach.")) : Task.FromResult(1);
        }
    }
}
