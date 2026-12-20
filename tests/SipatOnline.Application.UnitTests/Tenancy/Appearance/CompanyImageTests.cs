using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Appearance;

namespace SipatOnline.Application.UnitTests.Tenancy.Appearance;

/// <summary>From which addresses the logo and the banner of a company are seen.</summary>
public sealed class CompanyImageTests
{
    private static readonly Guid Company = Guid.NewGuid();
    private static readonly Guid Partner = Guid.NewGuid();

    private static CompanyImage ImageOf(Guid? partner) => new(Company, partner, [1], "image/png");

    [Fact]
    public void It_is_seen_at_the_company_at_its_partner_and_away_from_any_company()
    {
        Assert.True(ImageOf(Partner).IsSeenFrom(new TenantId(Company)));
        Assert.True(ImageOf(Partner).IsSeenFrom(new TenantId(Partner)));
        Assert.True(ImageOf(Partner).IsSeenFrom(null));
    }

    [Fact]
    public void It_is_not_seen_at_another_company_nor_at_another_partner()
    {
        Assert.False(ImageOf(Partner).IsSeenFrom(new TenantId(Guid.NewGuid())));
        Assert.False(ImageOf(null).IsSeenFrom(new TenantId(Partner)));
    }
}
