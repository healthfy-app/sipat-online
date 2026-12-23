using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Application.UnitTests.Tenancy.Orders;

public sealed class SiteOrderRulesTests
{
    [Theory]
    [InlineData("11.222.333/0001-81", "11222333000181")]
    [InlineData("15556212000127", "15556212000127")]
    [InlineData("12.abc.345/01de-35", "12ABC34501DE35")]
    public void A_cnpj_is_kept_without_its_punctuation(string typed, string kept) => Assert.Equal(kept, SiteOrderRules.Cnpj(typed));

    [Theory]
    [InlineData(null)]
    [InlineData("11.222.333/0001-82")]
    [InlineData("11111111111111")]
    [InlineData("1122233300018")]
    [InlineData("12ABC34501DEAB")]
    public void A_cnpj_that_does_not_add_up_is_refused(string? typed) => Assert.Null(SiteOrderRules.Cnpj(typed));

    [Theory]
    [InlineData("(11) 93226-4036", "11932264036")]
    [InlineData("11 3222-4036", "1132224036")]
    [InlineData("93226-4036", null)]
    [InlineData(null, null)]
    public void A_phone_needs_its_area_code(string? typed, string? kept) => Assert.Equal(kept, SiteOrderRules.Phone(typed));
}
