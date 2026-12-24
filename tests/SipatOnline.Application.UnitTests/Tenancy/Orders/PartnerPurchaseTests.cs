using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.Application.UnitTests.Tenancy.Fakes.Orders;
using SipatOnline.BuildingBlocks.Domain.Plans;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Domain.Orders;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Application.UnitTests.Tenancy.Orders;

/// <summary>"Nova empresa" of a partner's panel: the purchase is charged at the resale table and the company is born the partner's.</summary>
public sealed class PartnerPurchaseTests
{
    private readonly BoletoScene scene = new();

    private readonly Tenant partner = Tenant.CreatePartner("revenda-sul", "Revenda Sul", "11.444.777/0001-61", CompanyScene.Now).Value;

    public PartnerPurchaseTests() => scene.Tenants.Tenants.Add(partner);

    [Fact]
    public async Task Partner_pays_the_resale_table_and_the_company_is_its_own()
    {
        var resale = PlanPrices.Of(CompanyPlan.Ouro, 120, resale: true)!.Value.Value;

        Assert.True((await scene.PlaceAsync(BoletoScene.Good with { Value = resale, PartnerTicket = scene.PartnerTickets.Issue(partner.Id.Value) })).IsSuccess);
        Assert.True((await scene.ActivateAsync()).IsSuccess);

        Assert.Equal((981m, partner.Id.Value), (scene.Order.Value, scene.Order.PartnerId));
        Assert.Equal(partner.Id, scene.Tenants.Tenants.Single(tenant => tenant.Key.Value == "boa-safra").PartnerId);
    }

    [Fact]
    public async Task Resale_price_without_a_ticket_is_refused() =>
        Assert.False((await scene.PlaceAsync(BoletoScene.Good with { Value = 981m })).IsSuccess);

    [Fact]
    public async Task Ticket_that_is_not_one_is_refused()
    {
        var placed = await scene.PlaceAsync(BoletoScene.Good with { Value = 981m, PartnerTicket = "outro" });

        Assert.Equal(SiteOrderErrors.PartnerInvalid, placed.Error);
    }

    [Fact]
    public async Task Partner_turned_off_does_not_buy()
    {
        var ticket = scene.PartnerTickets.Issue(partner.Id.Value);
        scene.Tenants.Tenants[scene.Tenants.Tenants.IndexOf(partner)] = Tenant.Reconstitute(partner.Id, partner.Key.Value, partner.Name.Value,
            partner.Branding, partner.CreatedAt, isActive: false, new TenantRole(TenantKind.Partner, Cnpj: partner.Cnpj?.Value)).Value;

        Assert.Equal(SiteOrderErrors.PartnerInvalid, (await scene.PlaceAsync(BoletoScene.Good with { Value = 981m, PartnerTicket = ticket })).Error);
    }
}
