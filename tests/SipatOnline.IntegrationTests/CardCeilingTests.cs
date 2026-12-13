using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Infrastructure.Orders;

namespace SipatOnline.IntegrationTests;

/// <summary>How many cards the site tries in a stretch of time, whoever asks. Needs no database.</summary>
public sealed class CardCeilingTests
{
    private readonly Clock clock = new();

    [Fact]
    public void One_address_cannot_use_up_what_the_whole_site_may_try()
    {
        var ceiling = Ceiling(all: 5, each: 2);

        Assert.True(ceiling.TryTake("203.0.113.7"));
        Assert.True(ceiling.TryTake("203.0.113.7"));
        // the address is out of tries; every other buyer still has the site's
        Assert.False(ceiling.TryTake("203.0.113.7"));
        Assert.True(ceiling.TryTake("198.51.100.4"));
        Assert.True(ceiling.TryTake("198.51.100.4"));
        Assert.True(ceiling.TryTake("192.0.2.9"));

        // many addresses together stop at the site's own ceiling, and one refused there is not counted against its address
        Assert.False(ceiling.TryTake("192.0.2.9"));
        Assert.False(ceiling.TryTake("192.0.2.200"));
    }

    [Fact]
    public void The_count_starts_again_when_the_stretch_of_time_is_over()
    {
        var ceiling = Ceiling(all: 2, each: 1);
        Assert.True(ceiling.TryTake("203.0.113.7"));
        Assert.False(ceiling.TryTake("203.0.113.7"));

        clock.Now += new PicPayOptions().CardCeilingEvery - TimeSpan.FromSeconds(1);
        Assert.False(ceiling.TryTake("203.0.113.7"));

        clock.Now += TimeSpan.FromSeconds(1);
        Assert.True(ceiling.TryTake("203.0.113.7"));
        Assert.True(ceiling.TryTake("198.51.100.4"));
        Assert.False(ceiling.TryTake("192.0.2.9"));
    }

    [Fact]
    public void The_addresses_of_one_IPv6_network_count_as_one()
    {
        var ceiling = Ceiling(all: 5, each: 1);

        Assert.True(ceiling.TryTake("2001:db8:1:2::1"));
        Assert.False(ceiling.TryTake("2001:db8:1:2:ffff::9"));
        Assert.True(ceiling.TryTake("2001:db8:1:3::1"));
    }

    [Fact]
    public void Requests_without_an_address_share_one_count()
    {
        var ceiling = Ceiling(all: 5, each: 1);

        Assert.True(ceiling.TryTake(null));
        Assert.False(ceiling.TryTake(null));
        Assert.True(ceiling.TryTake("203.0.113.7"));
    }

    [Fact]
    public void What_ships_leaves_room_for_more_than_one_buyer_and_for_every_try_of_an_order()
    {
        var options = new PicPayOptions();

        Assert.True(options.CardCeiling >= 2 * options.CardCeilingEach);
        Assert.True(options.CardCeilingEach >= PayByCard.MostAttempts);
    }

    private CardCeiling Ceiling(int all, int each) => new(Options.Create(new PicPayOptions { CardCeiling = all, CardCeilingEach = each }), clock, NullLogger<CardCeiling>.Instance);

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 13, 12, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
