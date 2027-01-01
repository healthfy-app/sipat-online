using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Comments.Likes;

namespace SipatOnline.Application.UnitTests.Platform;

/// <summary>A list behind a number is asked for by an address, which anyone can write by hand.</summary>
public sealed class ListAskedTests
{
    private static readonly ColumnOrder<LikeColumn> Own = new(LikeColumn.LikedAt, true);

    [Theory]
    [InlineData(null, null, 0, 100)]
    [InlineData(-5, 0, 0, 1)]
    [InlineData(200, 5000, 200, 100)]
    public void What_is_not_a_stretch_becomes_the_nearest_one(int? offset, int? limit, int from, int most) =>
        Assert.Equal((from, most), (ListAsked.Of(offset, limit, null, null, null).Page.Offset, ListAsked.Of(offset, limit, null, null, null).Page.Limit));

    [Fact]
    public void Words_come_without_spaces_around_and_never_too_long()
    {
        Assert.Equal("ana", ListAsked.Of(null, null, "  ana ", null, null).Words);
        Assert.Null(ListAsked.Of(null, null, "   ", null, null).Words);
        Assert.Equal(ListAsked.LongestSearch, ListAsked.Of(null, null, new string('a', 500), null, null).Words!.Length);
    }

    [Fact]
    public void A_column_the_list_does_not_have_leaves_its_own_order()
    {
        Assert.Equal(new(LikeColumn.Name, false), ListAsked.Of(null, null, null, "name", null).OrderOr(Own));
        Assert.Equal(new(LikeColumn.Name, true), ListAsked.Of(null, null, null, "name", true).OrderOr(Own));
        foreach (var column in new[] { null, "", "salary", "1" }) Assert.Equal(Own, ListAsked.Of(null, null, null, column, false).OrderOr(Own));
    }
}
