using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Application.UnitTests.Tenancy.Orders;

public sealed class SiteOrderRulesTests
{
    [Theory]
    [InlineData("(11) 93226-4036", "11932264036")]
    [InlineData("11 3222-4036", "1132224036")]
    [InlineData("93226-4036", null)]
    [InlineData(null, null)]
    public void A_phone_needs_its_area_code(string? typed, string? kept) => Assert.Equal(kept, SiteOrderRules.Phone(typed));
}
