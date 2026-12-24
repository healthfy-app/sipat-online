using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.IntegrationTests.Support;

/// <summary>
/// What two people do at the same moment, in the order the test gives: the test holds in the database what all of them
/// need, each one arrives and waits behind the one before, and only then it lets go. The order is the same on a fast
/// machine and on a slow one.
/// </summary>
internal static class InLine
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    /// <param name="held">What holds it until the end of a transaction, in SQL.</param>
    /// <param name="changes">Each starts once the one before it is waiting.</param>
    public static async Task RunAsync(WebApplicationFactory<Program> server, FormattableString held, params Func<Task>[] changes)
    {
        await using var holding = server.Services.CreateAsyncScope();
        await using var watching = server.Services.CreateAsyncScope();
        var holder = holding.ServiceProvider.GetRequiredService<PlatformDbContext>();
        var watcher = watching.ServiceProvider.GetRequiredService<PlatformDbContext>();
        var started = new List<Task>();
        await using (var transaction = await holder.Database.BeginTransactionAsync())
        {
            await holder.Database.ExecuteSqlAsync(held);
            foreach (var change in changes)
            {
                started.Add(change());
                await ArrivedAsync(watcher, started);
            }

            await transaction.CommitAsync();
        }

        await Task.WhenAll(started);
    }

    private static async Task ArrivedAsync(PlatformDbContext watcher, List<Task> started)
    {
        var until = DateTimeOffset.UtcNow + Patience;
        while (await WaitingAsync(watcher) < started.Count)
        {
            if (started.Find(change => change.IsCompleted) is { } early)
            {
                // it failed, and says why here, or it went on without waiting for its turn
                await early;
                Assert.Fail("A change did not wait for what was being held.");
            }

            Assert.True(DateTimeOffset.UtcNow < until, "A change never came to its turn.");
            await Task.Delay(25);
        }
    }

    private static Task<int> WaitingAsync(PlatformDbContext watcher) =>
        watcher.Database.SqlQuery<int>($"""
            SELECT count(*)::int AS "Value" FROM pg_stat_activity WHERE datname = current_database() AND wait_event_type = 'Lock'
            """).SingleAsync();
}
