using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.Tenancy.Infrastructure.Quotes;

namespace SipatOnline.Application.UnitTests.Tenancy.Quotes;

public sealed class QuoteMailCeilingTests
{
    private readonly SteppedClock clock = new(new DateTimeOffset(2026, 12, 23, 12, 0, 0, TimeSpan.Zero));

    [Fact]
    public void A_mailbox_gets_three_in_an_hour_and_again_in_the_next()
    {
        var ceiling = Ceiling();

        for (var i = 0; i < 3; i++) Assert.True(ceiling.TryTake("ana@empresa.test"));
        Assert.False(ceiling.TryTake("ana@empresa.test"));
        Assert.True(ceiling.TryTake("bia@empresa.test"));

        clock.Now += TimeSpan.FromMinutes(59);
        Assert.False(ceiling.TryTake("ana@empresa.test"));
        clock.Now += TimeSpan.FromMinutes(1);
        Assert.True(ceiling.TryTake("ana@empresa.test"));
    }

    [Fact]
    public void The_whole_site_gets_sixty_in_an_hour()
    {
        var ceiling = Ceiling();

        for (var i = 0; i < 60; i++) Assert.True(ceiling.TryTake($"pessoa{i}@empresa.test"));
        Assert.False(ceiling.TryTake("outra@empresa.test"));

        clock.Now += TimeSpan.FromHours(1);
        Assert.True(ceiling.TryTake("outra@empresa.test"));
    }

    [Fact]
    public void The_notices_to_the_operation_have_their_own_ceiling()
    {
        var ceiling = Ceiling(new QuoteCeilingOptions { Ceiling = 1, CeilingEach = 1, NoticeCeiling = 2 });

        Assert.True(ceiling.TryTake("ana@empresa.test"));
        Assert.False(ceiling.TryTake("bia@empresa.test"));
        Assert.True(ceiling.TryTakeNotice());
        Assert.True(ceiling.TryTakeNotice());
        Assert.False(ceiling.TryTakeNotice());

        clock.Now += TimeSpan.FromHours(1);
        Assert.True(ceiling.TryTakeNotice());
    }

    [Theory]
    [InlineData(0, 3, 120, 60)]
    [InlineData(60, 0, 120, 60)]
    [InlineData(2, 3, 120, 60)]
    [InlineData(60, 3, 0, 60)]
    [InlineData(60, 3, 120, 0)]
    public void Options_that_would_close_the_door_are_refused(int ceiling, int each, int notices, int minutes) =>
        Assert.False(new QuoteCeilingOptions { Ceiling = ceiling, CeilingEach = each, NoticeCeiling = notices, CeilingEvery = TimeSpan.FromMinutes(minutes) }.IsValid);

    [Fact]
    public void The_options_the_site_starts_with_are_accepted() => Assert.True(new QuoteCeilingOptions().IsValid);

    private QuoteMailCeiling Ceiling(QuoteCeilingOptions? terms = null) =>
        new(Options.Create(terms ?? new QuoteCeilingOptions()), clock, NullLogger<QuoteMailCeiling>.Instance);
}
