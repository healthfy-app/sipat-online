using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Partners;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Application.UnitTests.Tenancy.Partners;

public sealed class LinkCompanyToPartnerTests
{
    private readonly CompanyScene scene = CompanyScene.Operation();
    private readonly Tenant company = Tenant.Create("aurora", "Aurora", CompanyScene.Now).Value;
    private readonly Tenant partner = Tenant.CreatePartner("revenda-sul", "Revenda Sul", "11.444.777/0001-61", CompanyScene.Now).Value;

    [Fact]
    public async Task Only_whose_the_company_is_is_kept_with_its_record()
    {
        Assert.True((await LinkAsync(partner.Id.Value)).IsSuccess);

        Assert.Equal(["begin", $"partner:{partner.Id.Value:D}", "audit:tenant.partner_linked", "commit"], scene.Journal);
        var record = Assert.Single(scene.Audit.Records);
        Assert.Equal((company.Id, "tenant", partner.Id.Value.ToString("D")), (record.TenantId, record.SubjectType, record.SubjectId));
    }

    [Fact]
    public async Task Refused_by_the_database_nothing_is_recorded()
    {
        Assert.Equal(PartnerErrors.DemoExists, (await LinkAsync(partner.Id.Value, PartnerErrors.DemoExists)).Error);

        Assert.Equal(["begin", $"partner:{partner.Id.Value:D}"], scene.Journal);
        Assert.Empty(scene.Audit.Records);
    }

    [Fact]
    public async Task Taken_from_nobody_nothing_changes()
    {
        Assert.True((await LinkAsync(null)).IsSuccess);

        Assert.Empty(scene.Journal);
    }

    private Task<Result<Done>> LinkAsync(Guid? partnerId, DomainError? refusal = null) =>
        new LinkCompanyToPartner(new PartnerDesk(scene.Actor, scene.TenantContext, scene.Audit, scene.Clock),
                new FakeTenantStore(scene.Journal, company, partner) { Refusal = refusal }, scene.Audited, scene.Lines)
            .HandleAsync(new LinkCompanyToPartnerCommand(company.Id.Value, partnerId), CancellationToken.None);
}
