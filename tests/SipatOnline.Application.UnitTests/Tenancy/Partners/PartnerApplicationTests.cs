using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.Application.UnitTests.Tenancy.Fakes.Orders;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Domain.Plans;
using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Application.Partners;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Application.UnitTests.Tenancy.Partners;

/// <summary>Someone asks on the site to be a partner, and SIPAT Online approves it or not.</summary>
public sealed class PartnerApplicationTests
{
    private static readonly Tenant Partner = Tenant.CreatePartner("revenda-sul", "Revenda Sul", "11.444.777/0001-61", CompanyScene.Now).Value;

    private readonly CompanyScene scene = CompanyScene.Operation(
        new CompanySettings(Partner.Id.Value, "revenda-sul", CompanyPlan.Bronze, null, Avatar3dDisabled: false, IsActive: false, AwaitingApproval: true));

    [Fact]
    public async Task Refused_it_gives_back_the_address_it_asked_for()
    {
        Assert.True((await DecideAsync(approve: false)).IsSuccess);

        var kept = scene.Store.Row(Partner.Id.Value);
        Assert.Equal((Partner.Key.GivenBack(Partner.Id).Value, false, false), (kept.Key, kept.IsActive, kept.AwaitingApproval));
        Assert.Equal(["begin", "save", "audit:partner.refused", "commit"], scene.Journal);
        Assert.Equal("revenda-sul", Assert.Single(scene.Audit.Records).Detail);
        Assert.Equal(PartnerErrors.NotWaiting, (await DecideAsync(approve: true)).Error);
    }

    [Fact]
    public async Task Approved_it_keeps_the_address_and_is_told()
    {
        Assert.True((await DecideAsync(approve: true)).IsSuccess);

        var kept = scene.Store.Row(Partner.Id.Value);
        Assert.Equal(("revenda-sul", true, false), (kept.Key, kept.IsActive, kept.AwaitingApproval));
        Assert.Equal(["begin", "save", "mail:PartnerApproved", "audit:partner.approved", "commit"], scene.Journal);
    }

    [Theory]
    [InlineData("seis-a7", true)]
    [InlineData("longa-o-bastante", false)]
    public async Task A_password_the_site_or_the_platform_refuses_makes_nothing(string password, bool acceptedByThePlatform)
    {
        var apply = new ApplyAsPartner(new NewAddress(new FakeTenantStore(scene.Journal), scene.Store, new FakePortalAddresses()),
            new FakePartnerManagers(scene.Journal) { Accepts = acceptedByThePlatform }, new FakeSiteMailOutbox(scene.Journal, scene.Clock), scene.Audited,
            new NoCeiling(), scene.Clock);

        var asked = await apply.HandleAsync(
            new ApplyAsPartnerCommand("revenda-norte", "Revenda Norte", "11.222.333/0001-81", "Ana Prado", "ana@revenda.test", "(11) 98888-7777", password), CancellationToken.None);

        Assert.Equal(PartnerErrors.ApplicationInvalid, asked.Error);
        Assert.Empty(scene.Journal);
    }

    private Task<Result<Done>> DecideAsync(bool approve) =>
        new DecidePartnerApplication(scene.Operator, new FakeTenantStore(scene.Journal, Partner), scene.Store, new FakeSiteMailOutbox(scene.Journal, scene.Clock))
            .HandleAsync(new DecidePartnerApplicationCommand(Partner.Id.Value, approve), CancellationToken.None);

    private sealed class NoCeiling : IPartnerApplicationCeiling
    {
        public bool TryTake() => true;

        public void GiveBack()
        {
        }
    }
}
