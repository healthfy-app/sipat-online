using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Internal;
using SipatOnline.Learning.Infrastructure;

namespace SipatOnline.IntegrationTests;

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

    private sealed class Clock : ISystemClock
    {
        public DateTimeOffset UtcNow { get; set; } = DateTimeOffset.UnixEpoch;
    }
}
