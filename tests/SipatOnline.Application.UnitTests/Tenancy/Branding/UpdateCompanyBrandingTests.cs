using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Branding;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Application.UnitTests.Tenancy.Branding;

public sealed class UpdateCompanyBrandingTests
{
    private readonly List<string> journal = [];
    private readonly Tenant tenant = CreateTenant();

    private UpdateCompanyBranding UseCase(Guid? workingIn, FakeCurrentActor actor) => new(
        new FakeTenantContext(workingIn), actor, new FakeTenantStore(journal, tenant), new FakeAuditTrail(journal),
        new UpdateTenantBrandingRequestValidator(), new FixedClock(CompanyScene.Now));

    [Fact]
    public async Task The_administrator_changes_the_look_and_the_audit_is_saved_with_it()
    {
        var result = await UseCase(tenant.Id.Value, FakeCurrentActor.Administrator).HandleAsync(
            new UpdateTenantBrandingRequest("https://cdn.example.com/logo.svg", "#aabbcc", "#ffffff", "brand.example.com"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(("#AABBCC", "brand.example.com"), (result.Value.PrimaryColor, result.Value.CustomDomain));
        Assert.Equal(new[] { "audit:tenant.branding.updated", "save" }, journal);
    }

    [Fact]
    public async Task Without_a_company_nothing_changes()
    {
        var result = await UseCase(null, FakeCurrentActor.Administrator).HandleAsync(
            new UpdateTenantBrandingRequest(null, "#123456", "#ffffff", null), CancellationToken.None);

        Refused.With(result, "tenant.context.required", ErrorKind.Validation);
        Assert.Equal(TenantBranding.Default, tenant.Branding);
        Assert.Empty(journal);
    }

    [Fact]
    public async Task Someone_who_does_not_administer_the_company_is_refused()
    {
        var result = await UseCase(tenant.Id.Value, new FakeCurrentActor(PlatformRoles.Participant, "person-1")).HandleAsync(
            new UpdateTenantBrandingRequest(null, "#123456", "#ffffff", null), CancellationToken.None);

        Refused.With(result, "tenant.branding.forbidden", ErrorKind.Forbidden);
        Assert.Equal(TenantBranding.Default, tenant.Branding);
        Assert.Empty(journal);
    }

    private static Tenant CreateTenant()
    {
        var result = Tenant.Create("empresa-xpto", "Empresa XPTO", CompanyScene.Now);
        Assert.True(result.IsSuccess);
        return result.Value;
    }
}
