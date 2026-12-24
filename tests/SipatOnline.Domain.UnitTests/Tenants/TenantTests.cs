using System.Text.RegularExpressions;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Domain.UnitTests.Tenants;

public sealed class TenantTests
{
    private const string Logo = "/api/tenant/logo/empresa-xpto?v=0123456789abcdef";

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
    [InlineData("OPS", "tenant.key.invalid")]
    [InlineData("www", "tenant.key.invalid")]
    public void Create_WithInvalidKey_ReturnsDomainError(string key, string expectedErrorCode)
    {
        var result = Tenant.Create(key, "Empresa XPTO", CreatedAt);

        Assert.False(result.IsSuccess);
        Assert.Equal(expectedErrorCode, result.Error.Code);
    }

    /// <summary>The site refuses the platform's names as the buyer types; a name reserved on one side only would sell an address that cannot be opened.</summary>
    [Fact]
    public void The_site_and_the_server_reserve_the_same_names()
    {
        var site = Regex.Match(File.ReadAllText(SiteAddresses()), @"reservedKeys = \[(?<names>[^\]]*)\]").Groups["names"].Value;

        Assert.Equal(TenantKey.Reserved.Order(StringComparer.Ordinal), Regex.Matches(site, "'(?<name>[^']+)'").Select(name => name.Groups["name"].Value).Order(StringComparer.Ordinal));
    }

    /// <summary>A name reserved after somebody had it is still theirs: the portal reads it as it was kept.</summary>
    [Fact]
    public void A_reserved_name_somebody_already_has_is_read() =>
        Assert.Equal("ops", Tenant.Reconstitute(TenantId.New(), "ops", "Empresa XPTO", TenantBranding.Default, CreatedAt, true).Value.Key.Value);

    /// <summary>Who was refused leaves its address to others, and what it keeps is still an address nobody else has.</summary>
    [Fact]
    public void What_is_left_of_an_address_given_back_still_fits_and_is_another_one()
    {
        var holder = TenantId.New();
        var left = TenantKey.Create(new string('a', TenantKey.MaximumLength)).Value.GivenBack(holder);

        Assert.Equal(TenantKey.MaximumLength, left.Value.Length);
        Assert.EndsWith($"a-recusado-{holder.Value.ToString("N")[^8..]}", left.Value, StringComparison.Ordinal);
        Assert.Equal(left, TenantKey.Kept(left.Value).Value);
    }

    /// <summary>One read from the database goes through the same checks as a new one, and keeps how it was found.</summary>
    [Fact]
    public void Reconstitute_checks_what_Create_checks_and_keeps_its_state()
    {
        var id = TenantId.New();

        var kept = Tenant.Reconstitute(id, "empresa-xpto", "Empresa XPTO", TenantBranding.Default, CreatedAt, isActive: false).Value;

        Assert.Equal((id, "empresa-xpto", false), (kept.Id, kept.Key.Value, kept.IsActive));
        Assert.Equal(TenantErrors.CreatedAtRequired, Tenant.Reconstitute(id, "empresa-xpto", "Empresa XPTO", TenantBranding.Default, default, true).Error);
        Assert.Equal(TenantErrors.NameRequired, Tenant.Reconstitute(id, "empresa-xpto", " ", TenantBranding.Default, CreatedAt, true).Error);
        Assert.Equal(TenantErrors.BrandingRequired, Tenant.Reconstitute(id, "empresa-xpto", "Empresa XPTO", null, CreatedAt, true).Error);
    }

    [Fact]
    public void Branding_NormalizesColorsAndKeepsThePortalsLogo()
    {
        var branding = TenantBranding.Create(Logo, "#aabbcc", "#010203").Value;

        Assert.Equal(("#AABBCC", "#010203", Logo), (branding.PrimaryColor.Value, branding.SecondaryColor.Value, branding.LogoReference));
    }

    /// <summary>The logo once could be an address of another site: it is not taken any more, and one kept from then does not break the portal.</summary>
    [Fact]
    public void A_logo_of_another_site_kept_from_before_reads_as_none() =>
        Assert.Null(TenantBranding.Reconstitute("https://cdn.example.com/logo.svg", "#123456", "#ffffff").Value.LogoReference);

    [Theory]
    [InlineData("javascript:alert(1)", "#123456", "#ffffff", "tenant.logo_reference.invalid")]
    [InlineData("https://cdn.example.com/logo.svg", "#123456", "#ffffff", "tenant.logo_reference.invalid")]
    [InlineData(null, "red", "#ffffff", "tenant.brand_color.invalid")]
    [InlineData(null, "#123456", "#fff", "tenant.brand_color.invalid")]
    public void Branding_WithInvalidValue_IsRefused(string? logoReference, string primaryColor, string secondaryColor, string expectedErrorCode) =>
        Assert.Equal(expectedErrorCode, TenantBranding.Create(logoReference, primaryColor, secondaryColor).Error.Code);

    private static string SiteAddresses()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            if (File.Exists(Path.Combine(folder.FullName, "SipatOnline.slnx"))) return Path.Combine(folder.FullName, "src", "Site", "src", "lib", "address.ts");
        }

        throw new FileNotFoundException("SipatOnline.slnx is in no folder above the tests.");
    }
}
