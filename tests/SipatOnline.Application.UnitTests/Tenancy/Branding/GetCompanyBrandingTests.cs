using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Branding;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Application.UnitTests.Tenancy.Branding;

public sealed class GetCompanyBrandingTests
{
    private const string Logo = "https://cdn.example.com/logo.svg";
    private const string Banner = "fedcba9876543210";

    private static CompanyBrandingView Company(CompanyPlan plan = CompanyPlan.Ouro, string? bannerVersion = null, bool avatar3dDisabled = false) =>
        new(CompanyScene.CompanyId, "donima", "Dônima", Logo, "#AABBCC", "#FFFFFF", null, plan, avatar3dDisabled, bannerVersion);

    private static Task<Result<TenantBrandingResponse>> Look(Guid? workingIn, bool onPlatformHost, params CompanyBrandingView[] companies) =>
        new GetCompanyBranding(new FakeTenantContext(workingIn), new FakeCompanyBrandingQueries(companies))
            .HandleAsync(new GetCompanyBrandingQuery(onPlatformHost), CancellationToken.None);

    [Fact]
    public async Task The_operation_address_without_a_company_shows_the_platform_look()
    {
        var result = await Look(null, onPlatformHost: true);

        Assert.True(result.IsSuccess);
        Assert.Equal(new TenantBrandingResponse("platform", "SIPAT Online", null, TenantBranding.Default.PrimaryColor.Value,
            TenantBranding.Default.SecondaryColor.Value, null, PlatformPortal: true), result.Value);
    }

    [Fact]
    public async Task A_plan_without_a_look_of_its_own_shows_the_standard_colors_without_logo_or_banner()
    {
        var result = await Look(CompanyScene.CompanyId, onPlatformHost: false, Company(CompanyPlan.Prata, bannerVersion: Banner));

        Assert.True(result.IsSuccess);
        Assert.Equal((null, null), (result.Value.LogoReference, result.Value.BannerReference));
        Assert.Equal((TenantBranding.Default.PrimaryColor.Value, TenantBranding.Default.SecondaryColor.Value),
            (result.Value.PrimaryColor, result.Value.SecondaryColor));
    }

    [Fact]
    public async Task The_banner_is_given_by_its_address_with_its_version()
    {
        var result = await Look(CompanyScene.CompanyId, onPlatformHost: false, Company(bannerVersion: Banner));

        Assert.True(result.IsSuccess);
        Assert.Equal($"/api/tenant/banner/donima?v={Banner}", result.Value.BannerReference);
        Assert.Equal((Logo, "#AABBCC", "#FFFFFF"), (result.Value.LogoReference, result.Value.PrimaryColor, result.Value.SecondaryColor));
        Assert.False(result.Value.PlatformPortal);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task The_3d_character_is_on_unless_the_operation_turned_it_off(bool turnedOff, bool on)
    {
        var result = await Look(CompanyScene.CompanyId, onPlatformHost: false, Company(avatar3dDisabled: turnedOff));

        Assert.Equal(on, result.Value.Avatar3d);
    }

    [Fact]
    public async Task The_operator_inside_a_company_gets_its_look_on_the_operation_address()
    {
        var result = await Look(CompanyScene.CompanyId, onPlatformHost: true, Company());

        Assert.True(result.IsSuccess);
        Assert.True(result.Value.PlatformPortal);
        Assert.Equal(("donima", "#AABBCC"), (result.Value.TenantKey, result.Value.PrimaryColor));
    }

    [Fact]
    public async Task Away_from_the_operation_and_without_a_company_it_is_refused()
    {
        Refused.With(await Look(null, onPlatformHost: false, Company()), "tenant.context.required", ErrorKind.Validation);
    }

    [Fact]
    public async Task A_company_that_is_not_there_is_not_found()
    {
        Refused.With(await Look(CompanyScene.CompanyId, onPlatformHost: false), "tenant.not_found", ErrorKind.NotFound);
    }
}
