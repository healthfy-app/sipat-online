using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.Application.UnitTests.Tenancy.Fakes.Orders;
using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Application.Partners;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Application.UnitTests.Tenancy.Partners;

/// <summary>A partner has one demonstration. The database refuses a second one, marked or opened at the same moment as another.</summary>
public sealed class PartnerDemoTests
{
    [Fact]
    public async Task A_second_one_marked_by_the_operation_is_refused_and_leaves_no_line()
    {
        var scene = CompanyScene.Operation();
        scene.Store.Refusal = PartnerErrors.DemoExists;

        var marked = await new ChangeCompanyDemo(scene.Desk).HandleAsync(new ChangeCompanyDemoCommand(CompanyScene.CompanyId, IsDemo: true), CancellationToken.None);

        Assert.Equal(PartnerErrors.DemoExists, marked.Error);
        // begun and never committed
        Assert.Equal(["begin"], scene.Journal);
    }

    [Fact]
    public async Task A_second_one_opened_by_the_partner_is_refused()
    {
        List<string> journal = [];
        var demo = Tenant.Create("vitrine", "Vitrine", CompanyScene.Now).Value;
        var addresses = new NewAddress(new FakeTenantStore(journal), new BoughtCompanies(journal) { Refusal = PartnerErrors.DemoExists }, new FakePortalAddresses());

        var opened = await addresses.OpenAsync(demo, born => born with { IsDemo = true }, CancellationToken.None);

        Assert.Equal(PartnerErrors.DemoExists, opened.Error);
    }
}
