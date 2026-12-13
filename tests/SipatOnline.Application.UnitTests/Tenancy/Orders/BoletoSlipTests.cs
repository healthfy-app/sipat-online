using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Application.UnitTests.Tenancy.Orders;

/// <summary>The bar code follows from the line; the two pairs are the examples of the gateway's own documentation.</summary>
public sealed class BoletoSlipTests
{
    private static readonly DateOnly Day = new(2026, 12, 14);

    [Theory]
    [InlineData("38090100060000112208433949490990511690000003199", "38095116900000031990100000001122083394949099")]
    [InlineData("38090100060000112356106123340991411550000002750", "38094115500000027500100000001123560612334099")]
    public void The_bar_code_is_the_line_in_the_order_the_banks_read_it(string line, string bars) => Assert.Equal(bars, new BoletoSlip(line, Day).Bars);

    [Fact]
    public void The_line_is_written_in_the_groups_a_boleto_prints() =>
        Assert.Equal("38090.10006 00001.122084 33949.490990 5 11690000003199", new BoletoSlip("38090100060000112208433949490990511690000003199", Day).Text);

    [Theory]
    [InlineData("")]
    [InlineData("3809010006000011220843394949099051169000000319")]
    [InlineData("3809010006000011220843394949099051169000000319X")]
    public void A_line_of_another_kind_has_no_bar_code_and_is_shown_as_it_came(string line)
    {
        var slip = new BoletoSlip(line, Day);

        Assert.Null(slip.Bars);
        if (line.Length != BoletoSlip.LineLength) Assert.Equal(line, slip.Text);
    }
}
