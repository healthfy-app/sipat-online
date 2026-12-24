using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Domain.Tenants;

/// <summary>
/// A company, or a partner that takes care of companies, as whoever arrives at its address finds it. Its settings and its
/// look are changed and kept on their own; the only change made here is who takes care of it.
/// </summary>
public sealed class Tenant
{
    private Tenant(TenantId id, TenantKey key, TenantName name, TenantBranding branding, DateTimeOffset createdAt)
    {
        Id = id;
        Key = key;
        Name = name;
        Branding = branding;
        CreatedAt = createdAt;
    }

    public TenantId Id { get; }

    public TenantKey Key { get; }

    public TenantName Name { get; }

    public TenantBranding Branding { get; }

    public DateTimeOffset CreatedAt { get; }

    public bool IsActive { get; private init; } = true;

    /// <summary>A company, or a partner that takes care of companies.</summary>
    public TenantKind Kind { get; private init; } = TenantKind.Company;

    /// <summary>The partner that takes care of this company; null for a direct sale and always for a partner.</summary>
    public TenantId? PartnerId { get; private set; }

    /// <summary>The registration of the company or the partner; always there for a partner.</summary>
    public Cnpj? Cnpj { get; private init; }

    public static Result<Tenant> Create(string? key, string? name, DateTimeOffset createdAt) =>
        Checked(TenantKey.Create(key), name, createdAt, (address, called) => new Tenant(TenantId.New(), address, called, TenantBranding.Default, createdAt));

    /// <summary>A partner: a reseller with its own address and brand, that takes care of companies.</summary>
    public static Result<Tenant> CreatePartner(string? key, string? name, string? cnpj, DateTimeOffset createdAt)
    {
        var registration = Cnpj.Create(cnpj);
        if (!registration.IsSuccess) return registration.Error;

        return Checked(TenantKey.Create(key), name, createdAt, (address, called) => new Tenant(TenantId.New(), address, called, TenantBranding.Default, createdAt)
        {
            Kind = TenantKind.Partner,
            Cnpj = registration.Value,
        });
    }

    /// <summary>One that already exists, as it was kept: a company sold directly when nothing else is said of it.</summary>
    public static Result<Tenant> Reconstitute(
        TenantId id,
        string? key,
        string? name,
        TenantBranding? branding,
        DateTimeOffset createdAt,
        bool isActive,
        TenantRole? role = null)
    {
        if (id.IsEmpty) return TenantErrors.IdRequired;
        if (branding is null) return TenantErrors.BrandingRequired;

        role ??= new TenantRole();
        return Checked(TenantKey.Kept(key), name, createdAt, (address, called) => new Tenant(id, address, called, branding, createdAt)
        {
            IsActive = isActive,
            Kind = role.Kind,
            PartnerId = role.Kind == TenantKind.Company ? role.PartnerId : null,
            Cnpj = Cnpj.Create(role.Cnpj) is { IsSuccess: true } registration ? registration.Value : null,
        });
    }

    /// <summary>The partner starts taking care of this company.</summary>
    public Result<Tenant> LinkToPartner(Tenant partner)
    {
        if (Kind == TenantKind.Partner) return TenantErrors.PartnerCannotHavePartner;
        if (partner.Kind != TenantKind.Partner) return TenantErrors.NotAPartner;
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

    /// <summary>What every one of them must have, new or read from the database, checked in one place.</summary>
    private static Result<Tenant> Checked(Result<TenantKey> address, string? name, DateTimeOffset createdAt, Func<TenantKey, TenantName, Tenant> make)
    {
        if (!address.IsSuccess) return address.Error;
        var called = TenantName.Create(name);
        if (!called.IsSuccess) return called.Error;
        if (createdAt == default) return TenantErrors.CreatedAtRequired;
        return Result<Tenant>.Success(make(address.Value, called.Value));
    }
}
