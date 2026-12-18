using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Domain.UnitTests.Tenants;

/// <summary>A partner is a tenant that takes care of companies: it has a CNPJ, and only companies point to it.</summary>
public sealed class PartnerTenantTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 18, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void CreatePartner_needs_a_valid_cnpj()
    {
        var partner = Tenant.CreatePartner("segura", "Segura Mais", "11.222.333/0001-81", Now);

        Assert.True(partner.IsSuccess);
        Assert.Equal(TenantKind.Partner, partner.Value.Kind);
        Assert.Equal("11222333000181", partner.Value.Cnpj!.Value);
        Assert.Null(partner.Value.PartnerId);

        Assert.Equal(TenantErrors.CnpjInvalid, Tenant.CreatePartner("segura", "Segura Mais", "123", Now).Error);
        Assert.Equal(TenantErrors.CnpjInvalid, Tenant.CreatePartner("segura", "Segura Mais", "11.222.333/0001-82", Now).Error);
        Assert.Equal(TenantErrors.CnpjInvalid, Tenant.CreatePartner("segura", "Segura Mais", "11111111111111", Now).Error);
        Assert.Equal(TenantErrors.CnpjInvalid, Tenant.CreatePartner("segura", "Segura Mais", null, Now).Error);
    }

    [Fact]
    public void A_company_is_a_company_by_default()
    {
        var company = Tenant.Create("donima", "Dônima", Now).Value;

        Assert.Equal(TenantKind.Company, company.Kind);
        Assert.Null(company.PartnerId);
        Assert.Null(company.Cnpj);
    }

    [Fact]
    public void A_company_links_only_to_a_partner()
    {
        var partner = Tenant.CreatePartner("segura", "Segura Mais", "11222333000181", Now).Value;
        var otherPartner = Tenant.CreatePartner("protege", "Protege", "11222333000181", Now).Value;
        var company = Tenant.Create("donima", "Dônima", Now).Value;
        var otherCompany = Tenant.Create("triwatt", "Triwatt", Now).Value;

        Assert.True(company.LinkToPartner(partner).IsSuccess);
        Assert.Equal(partner.Id, company.PartnerId);

        Assert.Equal(TenantErrors.NotAPartner, otherCompany.LinkToPartner(company).Error);
        Assert.Equal(TenantErrors.PartnerCannotHavePartner, partner.LinkToPartner(otherPartner).Error);
    }

    [Fact]
    public void Unlink_returns_false_when_there_was_no_partner()
    {
        var partner = Tenant.CreatePartner("segura", "Segura Mais", "11222333000181", Now).Value;
        var company = Tenant.Create("donima", "Dônima", Now).Value;

        Assert.False(company.UnlinkFromPartner());
        company.LinkToPartner(partner);
        Assert.True(company.UnlinkFromPartner());
        Assert.Null(company.PartnerId);
    }
}
