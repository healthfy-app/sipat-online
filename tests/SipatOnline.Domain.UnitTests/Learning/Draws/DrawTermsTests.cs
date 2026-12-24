using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Draws;

namespace SipatOnline.Domain.UnitTests.Learning.Draws;

/// <summary>The units a draw is asked for.</summary>
public sealed class DrawTermsTests
{
    [Fact]
    public void A_draw_reaches_so_many_units_and_not_one_more()
    {
        Assert.Equal(DrawTerms.MaximumUnits, Of(DrawTerms.MaximumUnits).Value.UnitIds.Count);
        Assert.Equal(PrizeDrawErrors.UnitsTooMany, Of(DrawTerms.MaximumUnits + 1).Error);
        Assert.Equal(PrizeDrawErrors.UnitsRequired, Of(0).Error);
    }

    private static Result<DrawTerms> Of(int units) =>
        DrawTerms.Read(DrawMode.Unit, DrawRule.Everyone, DrawChances.One, [.. Enumerable.Range(0, units).Select(_ => Guid.NewGuid())]);
}
