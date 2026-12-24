using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Internal;
using SipatOnline.IntegrationTests.Support;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Infrastructure;
using SipatOnline.Learning.Infrastructure.Ranking;

namespace SipatOnline.IntegrationTests.Learning.Ranking;

/// <summary>What a whole company asks at the same moment goes to the database once.</summary>
public sealed class ShortMemoryTests
{
    [Fact]
    public async Task One_reads_and_everyone_else_waits_for_what_it_read()
    {
        var memory = new ShortMemory(new MemoryCache(new MemoryCacheOptions()));
        var (reads, open) = (0, new TaskCompletionSource());

        var asked = Enumerable.Range(0, 50).Select(_ => memory.KeptAsync("ranking", _ => 60_000, async _ =>
        {
            Interlocked.Increment(ref reads);
            await open.Task;
            return "lido";
        }, default)).ToArray();
        open.SetResult();

        Assert.All(await Task.WhenAll(asked), answer => Assert.Equal("lido", answer));
        Assert.Equal(1, reads);
    }

    [Fact]
    public async Task It_is_read_again_when_it_is_as_old_as_it_may_be_and_after_a_reading_that_failed()
    {
        var clock = new Clock();
        var memory = new ShortMemory(new MemoryCache(new MemoryCacheOptions { Clock = clock }));
        var reads = 0;
        Task<string?> Ask() => memory.KeptAsync<string>("ranking", _ => 20_000, _ => ++reads == 1 ? throw new TimeoutException() : Task.FromResult<string?>($"leitura {reads}"), default);

        await Assert.ThrowsAsync<TimeoutException>(Ask);
        Assert.Equal("leitura 2", await Ask());
        clock.UtcNow = clock.UtcNow.AddSeconds(19);
        Assert.Equal("leitura 2", await Ask());
        clock.UtcNow = clock.UtcNow.AddSeconds(2);
        Assert.Equal("leitura 3", await Ask());
    }

    [Fact]
    public async Task What_was_not_found_is_not_looked_for_again()
    {
        var memory = new ShortMemory(new MemoryCache(new MemoryCacheOptions()));
        var reads = 0;
        Task<string?> Ask() => memory.KeptAsync<string>("sorteio", found => found is null ? 60_000 : 1, _ => Task.FromResult<string?>(++reads == 1 ? null : "achado"), default);

        Assert.Null(await Ask());
        Assert.Null(await Ask());
        Assert.Equal(1, reads);
    }

    [Fact]
    public async Task What_is_slow_in_one_memory_holds_nobody_in_another()
    {
        var cache = new MemoryCache(new MemoryCacheOptions());
        var (ranking, draws, open) = (new ShortMemory(cache), new ShortMemory(cache), new TaskCompletionSource());
        var slow = ranking.KeptAsync<string>("a mesma chave cai na mesma porta", _ => 60_000, async _ =>
        {
            await open.Task;
            return "ranking";
        }, default);

        var drawn = await draws.KeptAsync<string>("a mesma chave cai na mesma porta", _ => 60_000, _ => Task.FromResult<string?>("sorteio"), default)
            .WaitAsync(TimeSpan.FromSeconds(10));
        open.SetResult();

        Assert.Equal(("sorteio", "ranking"), (drawn, await slow));
    }

    [Fact]
    public async Task In_the_server_adding_up_a_ranking_holds_nobody_who_watches_a_draw()
    {
        await using var factory = new SipatOnlineApiFactory();
        var (ranking, draws, open) = (factory.Services.GetRequiredService<RankingMemory>(), factory.Services.GetRequiredService<IShortMemory>(), new TaskCompletionSource());
        var slow = ranking.KeptAsync("a mesma chave cai na mesma porta", async _ =>
        {
            await open.Task;
            return "ranking";
        }, default);

        var drawn = await draws.KeptAsync<string>("a mesma chave cai na mesma porta", _ => 60_000, _ => Task.FromResult<string?>("sorteio"), default)
            .WaitAsync(TimeSpan.FromSeconds(10));
        open.SetResult();

        Assert.Equal(("sorteio", "ranking"), (drawn, await slow));
    }

    private sealed class Clock : ISystemClock
    {
        public DateTimeOffset UtcNow { get; set; } = DateTimeOffset.UnixEpoch;
    }
}
