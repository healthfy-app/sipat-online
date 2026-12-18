using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Domain.Tenants;

public sealed class Tenant
{
    private Tenant(
        TenantId id,
        TenantKey key,
        TenantName name,
        TenantBranding branding,
        DateTimeOffset createdAt)
    {
        Id = id;
        Key = key;
        Name = name;
        Branding = branding;
        CreatedAt = createdAt;
        IsActive = true;
    }

    public TenantId Id { get; }

    public TenantKey Key { get; }

    public TenantName Name { get; private set; }

    public TenantBranding Branding { get; private set; }

    public DateTimeOffset CreatedAt { get; }

    public bool IsActive { get; private set; }

    /// <summary>A company, or a partner that takes care of companies.</summary>
    public TenantKind Kind { get; private init; } = TenantKind.Company;

    /// <summary>The partner that takes care of this company; null for a direct sale and always for a partner.</summary>
    public TenantId? PartnerId { get; private set; }

    /// <summary>The registration of the company or the partner; always there for a partner.</summary>
    public Cnpj? Cnpj { get; private init; }

    /// <summary>A partner: a reseller with its own address and brand, that takes care of companies.</summary>
    public static Result<Tenant> CreatePartner(string? key, string? name, string? cnpj, DateTimeOffset createdAt)
    {
        var cnpjResult = Cnpj.Create(cnpj);
        if (!cnpjResult.IsSuccess) return Result<Tenant>.Failure(cnpjResult.Error);

        var tenant = Create(key, name, createdAt);
        return tenant.IsSuccess
            ? Result<Tenant>.Success(new Tenant(tenant.Value.Id, tenant.Value.Key, tenant.Value.Name, tenant.Value.Branding, createdAt)
            {
                Kind = TenantKind.Partner,
                Cnpj = cnpjResult.Value
            })
            : tenant;
    }

    /// <summary>The partner starts taking care of this company.</summary>
    public Result<Tenant> LinkToPartner(Tenant partner)
    {
        if (Kind == TenantKind.Partner) return Result<Tenant>.Failure(TenantErrors.PartnerCannotHavePartner);
        if (partner.Kind != TenantKind.Partner) return Result<Tenant>.Failure(TenantErrors.NotAPartner);
        PartnerId = partner.Id;
        return Result<Tenant>.Success(this);
    }

    /// <summary>The company becomes a direct sale again; false when no partner took care of it.</summary>
    public bool UnlinkFromPartner()
    {
        if (PartnerId is null) return false;
        PartnerId = null;
        return true;
    }

    public static Result<Tenant> Create(string? key, string? name, DateTimeOffset createdAt)
    {
        var keyResult = TenantKey.Create(key);
        if (!keyResult.IsSuccess)
        {
            return Result<Tenant>.Failure(keyResult.Error);
        }

        var nameResult = TenantName.Create(name);
        if (!nameResult.IsSuccess)
        {
            return Result<Tenant>.Failure(nameResult.Error);
        }

        if (createdAt == default)
        {
            return Result<Tenant>.Failure(
                TenantErrors.CreatedAtRequired);
        }

        return Result<Tenant>.Success(
            new Tenant(TenantId.New(), keyResult.Value, nameResult.Value, TenantBranding.Default, createdAt));
    }

    public static Result<Tenant> Reconstitute(
        TenantId id,
        string? key,
        string? name,
        TenantBranding? branding,
        DateTimeOffset createdAt,
        bool isActive,
        TenantKind kind = TenantKind.Company,
        TenantId? partnerId = null,
        string? cnpj = null)
    {
        if (id.IsEmpty)
        {
            return Result<Tenant>.Failure(
                TenantErrors.IdRequired);
        }

        if (branding is null)
        {
            return Result<Tenant>.Failure(
                TenantErrors.BrandingRequired);
        }

        var keyResult = TenantKey.Create(key);
        if (!keyResult.IsSuccess)
        {
            return Result<Tenant>.Failure(keyResult.Error);
        }

        var nameResult = TenantName.Create(name);
        if (!nameResult.IsSuccess)
        {
            return Result<Tenant>.Failure(nameResult.Error);
        }

        if (createdAt == default)
        {
            return Result<Tenant>.Failure(
                TenantErrors.CreatedAtRequired);
        }

        return Result<Tenant>.Success(
            new Tenant(id, keyResult.Value, nameResult.Value, branding, createdAt)
            {
                IsActive = isActive,
                Kind = kind,
                PartnerId = kind == TenantKind.Company ? partnerId : null,
                Cnpj = Cnpj.Create(cnpj) is { IsSuccess: true } registration ? registration.Value : null
            });
    }

    public Result<Tenant> UpdateBranding(
        string? logoReference,
        string? primaryColor,
        string? secondaryColor,
        string? customDomain)
    {
        if (!IsActive)
        {
            return Result<Tenant>.Failure(
                TenantErrors.Inactive);
        }

        var brandingResult = TenantBranding.Create(
            logoReference,
            primaryColor,
            secondaryColor,
            customDomain);
        if (!brandingResult.IsSuccess)
        {
            return Result<Tenant>.Failure(brandingResult.Error);
        }

        Branding = brandingResult.Value;
        return Result<Tenant>.Success(this);
    }

    public bool Deactivate()
    {
        if (!IsActive)
        {
            return false;
        }

        IsActive = false;
        return true;
    }
}
