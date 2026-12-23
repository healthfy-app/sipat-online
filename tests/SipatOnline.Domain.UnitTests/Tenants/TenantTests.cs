using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Domain.UnitTests.Tenants;

public sealed class TenantTests
{
    private static readonly DateTimeOffset CreatedAt =
        new(2026, 10, 21, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_WithValidValues_NormalizesKeyAndUsesDefaultBranding()
    {
        var result = Tenant.Create("  Empresa-XPTO  ", "  Empresa XPTO  ", CreatedAt);

        Assert.True(result.IsSuccess);
        Assert.Equal("empresa-xpto", result.Value.Key.Value);
        Assert.Equal("Empresa XPTO", result.Value.Name.Value);
        Assert.Equal(TenantBranding.Default, result.Value.Branding);
        Assert.True(result.Value.IsActive);
    }

    [Theory]
    [InlineData("", "tenant.key.required")]
    [InlineData("-empresa", "tenant.key.invalid")]
    [InlineData("empresa-", "tenant.key.invalid")]
    [InlineData("empresa xpto", "tenant.key.invalid")]
    [InlineData("empresa_xpto", "tenant.key.invalid")]
    [InlineData("api", "tenant.key.invalid")]
    [InlineData("www", "tenant.key.invalid")]
    public void Create_WithInvalidKey_ReturnsDomainError(string key, string expectedErrorCode)
    {
        var result = Tenant.Create(key, "Empresa XPTO", CreatedAt);

        Assert.False(result.IsSuccess);
        Assert.Equal(expectedErrorCode, result.Error.Code);
    }

    /// <summary>One read from the database goes through the same checks as a new one, and keeps how it was found.</summary>
    [Fact]
    public void Reconstitute_checks_what_Create_checks_and_keeps_its_state()
    {
        var id = SipatOnline.BuildingBlocks.Domain.TenantId.New();

        var kept = Tenant.Reconstitute(id, "empresa-xpto", "Empresa XPTO", TenantBranding.Default, CreatedAt, isActive: false).Value;

        Assert.Equal((id, "empresa-xpto", false), (kept.Id, kept.Key.Value, kept.IsActive));
        Assert.Equal(TenantErrors.CreatedAtRequired, Tenant.Reconstitute(id, "empresa-xpto", "Empresa XPTO", TenantBranding.Default, default, true).Error);
        Assert.Equal(TenantErrors.NameRequired, Tenant.Reconstitute(id, "empresa-xpto", " ", TenantBranding.Default, CreatedAt, true).Error);
        Assert.Equal(TenantErrors.BrandingRequired, Tenant.Reconstitute(id, "empresa-xpto", "Empresa XPTO", null, CreatedAt, true).Error);
    }

    [Fact]
    public void Branding_NormalizesColorsAndDomain()
    {
        var branding = TenantBranding.Create("https://cdn.example.com/logo.svg", "#aabbcc", "#010203", "Cursos.Example.com.").Value;

        Assert.Equal(("#AABBCC", "#010203"), (branding.PrimaryColor.Value, branding.SecondaryColor.Value));
        Assert.Equal(("cursos.example.com", "https://cdn.example.com/logo.svg"), (branding.CustomDomain, branding.LogoReference));
    }

    [Theory]
    [InlineData("javascript:alert(1)", "#123456", "#ffffff", null, "tenant.logo_reference.invalid")]
    [InlineData(null, "red", "#ffffff", null, "tenant.brand_color.invalid")]
    [InlineData(null, "#123456", "#fff", null, "tenant.brand_color.invalid")]
    [InlineData(null, "#123456", "#ffffff", "https://example.com", "tenant.custom_domain.invalid")]
    [InlineData(null, "#123456", "#ffffff", "bad domain", "tenant.custom_domain.invalid")]
    public void Branding_WithInvalidValue_IsRefused(string? logoReference, string primaryColor, string secondaryColor, string? customDomain, string expectedErrorCode) =>
        Assert.Equal(expectedErrorCode, TenantBranding.Create(logoReference, primaryColor, secondaryColor, customDomain).Error.Code);
}
