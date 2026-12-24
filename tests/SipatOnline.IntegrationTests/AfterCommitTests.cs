using Microsoft.Extensions.DependencyInjection;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Infrastructure.Persistence;
using Testcontainers.PostgreSql;

namespace SipatOnline.IntegrationTests;

/// <summary>What waits for a change to be in the database runs once, after its commit, and never when it is taken back.</summary>
public sealed class AfterCommitTests
{
    [DockerFact]
    public async Task It_runs_once_after_the_commit_whoever_opened_the_transaction_and_never_when_taken_back()
    {
        await using var postgres = new PostgreSqlBuilder("postgres:16-alpine").Build();
        await postgres.StartAsync();
        await using var factory = new SipatOnlineApiFactory(postgres.GetConnectionString());
        await using var scope = factory.Services.CreateAsyncScope();
        var afterCommit = scope.ServiceProvider.GetRequiredService<AfterCommit>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IApplicationUnitOfWork>();
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        List<string> ran = [];

        afterCommit.Run(() => ran.Add("no transaction"));
        Assert.Equal(["no transaction"], ran);

        ran.Clear();
        await using (await unitOfWork.BeginTransactionAsync(default)) afterCommit.Run(() => ran.Add("taken back"));
        afterCommit.Run(() => ran.Add("after it"));
        Assert.Equal(["after it"], ran);

        ran.Clear();
        await using (var outer = await unitOfWork.BeginTransactionAsync(default))
        {
            await using (var inner = await unitOfWork.BeginTransactionAsync(default))
            {
                afterCommit.Run(() => ran.Add("inner"));
                await inner.CommitAsync(default);
            }

            afterCommit.Run(() => ran.Add("outer"));
            Assert.Empty(ran);
            await outer.CommitAsync(default);
        }

        Assert.Equal(["inner", "outer"], ran);

        ran.Clear();
        await using (var byHand = await db.Database.BeginTransactionAsync())
        {
            afterCommit.Run(() => ran.Add("by hand"));
            Assert.Empty(ran);
            await byHand.CommitAsync();
        }

        Assert.Equal(["by hand"], ran);
    }
}
