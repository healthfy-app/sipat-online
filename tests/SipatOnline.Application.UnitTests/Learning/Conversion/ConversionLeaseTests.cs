namespace SipatOnline.Application.UnitTests.Learning.Conversion;

/// <summary>A job stays this instance's while it converts, and the conversion is told as soon as it no longer is.</summary>
public sealed class ConversionLeaseTests
{
    private readonly Guid job = Guid.NewGuid();
    private readonly ConversionScene scene = new();

    [Fact]
    public async Task Each_renewal_takes_the_end_of_the_lease_further()
    {
        await using var lease = scene.Lease(job);

        Assert.Equal("until 04:32:30", await RenewAsync());
        Assert.Equal("until 04:33:00", await RenewAsync());
        Assert.False(lease.IsLost);
    }

    [Fact]
    public async Task A_job_another_worker_took_is_lost_at_once_and_no_longer_renewed()
    {
        await using var lease = scene.Lease(job);
        scene.Renewal.Answer = _ => Task.FromResult(false);

        Assert.Equal("until 04:32:30", await RenewAsync());
        Assert.Equal("no longer owned", await scene.Renewal.NextAsync());
        await ConversionScene.LostAsync(lease);
        await scene.Clock.StoppedAsync();
    }

    [Fact]
    public async Task A_renewal_that_fails_is_tried_again_until_the_lease_runs_out()
    {
        await using var lease = scene.Lease(job);
        Assert.Equal("until 04:32:30", await RenewAsync());

        scene.Renewal.Answer = _ => throw new IOException();
        foreach (var until in new[] { "04:33:00", "04:33:30", "04:34:00" })
        {
            Assert.Equal($"until {until}", await RenewAsync());
            Assert.Equal("not renewed", await scene.Renewal.NextAsync());
        }

        Assert.False(lease.IsLost);
        // 04:32:30, the end it was given by the only renewal that worked
        Assert.Equal("until 04:34:30", await RenewAsync());
        Assert.Equal("expired", await scene.Renewal.NextAsync());
        await ConversionScene.LostAsync(lease);
    }

    [Fact]
    public async Task When_the_conversion_ends_a_renewal_under_way_is_cut_short_and_is_not_reported()
    {
        var lease = scene.Lease(job);
        scene.Renewal.Answer = async stopped =>
        {
            await Task.Delay(Timeout.Infinite, stopped);
            return true;
        };
        Assert.Equal("until 04:32:30", await RenewAsync());

        await lease.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal((false, 0), (lease.IsLost, scene.Renewal.Unread));
    }

    /// <summary>The time of one more renewal, and what it asked for.</summary>
    private async Task<string> RenewAsync()
    {
        await scene.Clock.PassAsync(ConversionScene.Settings.RenewEvery);
        return await scene.Renewal.NextAsync();
    }
}
