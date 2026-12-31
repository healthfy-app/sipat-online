using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Domain.UnitTests.BuildingBlocks;

/// <summary>A list in memory in the order of a column, as the tables of the screens show it.</summary>
public sealed class OrderedListsTests
{
    private static readonly (string? Name, int Number)[] Rows = [("Zeca", 1), (null, 2), ("Águia", 2), ("bia", 1)];

    [Fact]
    public void Names_are_read_in_portuguese_and_who_has_none_comes_last_both_ways()
    {
        Assert.Equal(["Águia", "bia", "Zeca", null], Rows.ByText(row => row.Name, descending: false).Select(row => row.Name));
        Assert.Equal(["Zeca", "bia", "Águia", null], Rows.ByText(row => row.Name, descending: true).Select(row => row.Name));
    }

    [Fact]
    public void The_ones_that_draw_stay_as_they_came()
    {
        Assert.Equal(["Zeca", "bia", null, "Águia"], Rows.ByNumber(row => row.Number, descending: false).Select(row => row.Name));
        Assert.Equal([null, "Águia", "Zeca", "bia"], Rows.ByNumber(row => row.Number, descending: true).Select(row => row.Name));
    }
}
