using SipatOnline.Learning.Domain.Captions;
using SipatOnline.Learning.Domain.Dubs;

namespace SipatOnline.Domain.UnitTests.Learning.Dubs;

/// <summary>Where each spoken sentence of a dub goes.</summary>
public sealed class DubTimingTests
{
    private static readonly CaptionSentence[] Sentences =
    [
        new(1.0, 4.0, "uno"),
        new(5.0, 7.0, "dos"),
        new(8.0, 9.0, "tres")
    ];

    [Fact]
    public void A_sentence_that_fits_starts_with_the_original_at_its_own_speed()
    {
        var plan = DubTiming.Plan(Sentences, [2.0, 1.0, 1.0], 1.35);

        Assert.Equal([new DubPlace(1.0, 1.0), new DubPlace(5.0, 1.0), new DubPlace(8.0, 1.0)], plan);
    }

    [Fact]
    public void A_longer_sentence_is_sped_up_only_as_much_as_it_needs()
    {
        var plan = DubTiming.Plan(Sentences, [4.74, 1.0, 1.0], 1.35);

        Assert.Equal(1.0, plan[0].Start, 3);
        Assert.Equal(1.2, plan[0].Tempo, 3);
        Assert.Equal(5.0, plan[1].Start, 3);
    }

    [Fact]
    public void What_does_not_fit_even_at_full_speed_pushes_the_next_sentence()
    {
        var plan = DubTiming.Plan(Sentences, [8.1, 1.0, 1.0], 1.35);

        Assert.Equal(1.35, plan[0].Tempo, 3);
        Assert.Equal(7.05, plan[1].Start, 3);
        Assert.True(plan[2].Start >= plan[1].Start + 1.0 / plan[1].Tempo);
    }
}
