using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Infrastructure.Tenancy;

namespace SipatOnline.Infrastructure.Identity;

/// <summary>A unit (plant, branch) of one company; picked from a list, never created by the HR import.</summary>
public sealed class CompanyUnitEntity
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public string Name { get; set; } = string.Empty;

    /// <summary>Name without accents or case, with normalized spaces; unique per company.</summary>
    public string NameKey { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>The operation left this unit out of the company's chat: it has no group of its own.</summary>
    public bool ChatDisabled { get; set; }

    /// <summary>The IBGE code of the city the unit is in, for the operation's map; none until the operation says it.</summary>
    public int? CityCode { get; set; }

    public string? Contact { get; set; }

    public string? Address { get; set; }
}

/// <summary>A sector of one company; picked from a list, never created by the HR import.</summary>
public sealed class CompanySectorEntity
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public string Name { get; set; } = string.Empty;

    /// <summary>Name without accents or case, with normalized spaces; unique per company.</summary>
    public string NameKey { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTimeOffset CreatedAt { get; set; }
}

/// <summary>Which optional profile fields a company requires when creating a participant. No row means all false.</summary>
public sealed class CompanyProfileRulesEntity
{
    public Guid TenantId { get; set; }

    public bool RequireRegistration { get; set; }

    public bool RequireEmail { get; set; }

    public bool RequirePhone { get; set; }

    public bool RequireUnit { get; set; }

    public bool RequireSector { get; set; }
}

public sealed class CompanyUnitEntityConfiguration : IEntityTypeConfiguration<CompanyUnitEntity>
{
    public void Configure(EntityTypeBuilder<CompanyUnitEntity> builder)
    {
        builder.ToTable("CompanyUnits", "identity");
        builder.HasKey(unit => unit.Id);
        builder.Property(unit => unit.Id).ValueGeneratedNever();
        builder.Property(unit => unit.Name).HasMaxLength(100).IsRequired();
        builder.Property(unit => unit.Contact).HasMaxLength(PlaceText.ContactLength);
        builder.Property(unit => unit.Address).HasMaxLength(PlaceText.AddressLength);
        builder.Property(unit => unit.NameKey).HasMaxLength(100).IsRequired();
        builder.Property(unit => unit.IsActive).IsRequired();
        builder.Property(unit => unit.CreatedAt).IsRequired();
        builder.HasOne<TenantEntity>()
            .WithMany()
            .HasForeignKey(unit => unit.TenantId)
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired();
        builder.HasIndex(unit => new { unit.TenantId, unit.NameKey }).IsUnique();
    }
}

public sealed class CompanySectorEntityConfiguration : IEntityTypeConfiguration<CompanySectorEntity>
{
    public void Configure(EntityTypeBuilder<CompanySectorEntity> builder)
    {
        builder.ToTable("CompanySectors", "identity");
        builder.HasKey(sector => sector.Id);
        builder.Property(sector => sector.Id).ValueGeneratedNever();
        builder.Property(sector => sector.Name).HasMaxLength(100).IsRequired();
        builder.Property(sector => sector.NameKey).HasMaxLength(100).IsRequired();
        builder.Property(sector => sector.IsActive).IsRequired();
        builder.Property(sector => sector.CreatedAt).IsRequired();
        builder.HasOne<TenantEntity>()
            .WithMany()
            .HasForeignKey(sector => sector.TenantId)
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired();
        builder.HasIndex(sector => new { sector.TenantId, sector.NameKey }).IsUnique();
    }
}

public sealed class CompanyProfileRulesEntityConfiguration : IEntityTypeConfiguration<CompanyProfileRulesEntity>
{
    public void Configure(EntityTypeBuilder<CompanyProfileRulesEntity> builder)
    {
        builder.ToTable("CompanyProfileRules", "identity");
        builder.HasKey(rules => rules.TenantId);
        builder.Property(rules => rules.TenantId).ValueGeneratedNever();
        builder.HasOne<TenantEntity>()
            .WithMany()
            .HasForeignKey(rules => rules.TenantId)
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired();
    }
}

/// <summary>
/// A sector that exists inside a unit (the HR of Minas). The sector's name is one for the whole company, so the HR of
/// Minas and the HR of São Paulo are the same sector in two units.
/// </summary>
public sealed class CompanyUnitSectorEntity
{
    public Guid UnitId { get; set; }

    public Guid SectorId { get; set; }

    public Guid TenantId { get; set; }
}

/// <summary>
/// A unit someone coordinates. Who has at least one is a coordinator: it is kept nowhere else, so there is nothing to
/// disagree with it. It goes with the person and with the unit.
/// </summary>
public sealed class UnitCoordinatorEntity
{
    public Guid UserId { get; set; }

    public Guid UnitId { get; set; }

    public Guid TenantId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>Who delegated it.</summary>
    public Guid? CreatedBy { get; set; }
}

public sealed class UnitCoordinatorEntityConfiguration : IEntityTypeConfiguration<UnitCoordinatorEntity>
{
    public void Configure(EntityTypeBuilder<UnitCoordinatorEntity> builder)
    {
        builder.ToTable("UnitCoordinators", "identity");
        builder.HasKey(item => new { item.UserId, item.UnitId });
        builder.Property(item => item.TenantId).IsRequired();
        builder.Property(item => item.CreatedAt).IsRequired();
        builder.HasIndex(item => item.UnitId);
        builder.HasIndex(item => item.TenantId);
        builder.HasOne<PlatformIdentityUser>().WithMany().HasForeignKey(item => item.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<CompanyUnitEntity>().WithMany().HasForeignKey(item => item.UnitId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class CompanyUnitSectorEntityConfiguration : IEntityTypeConfiguration<CompanyUnitSectorEntity>
{
    public void Configure(EntityTypeBuilder<CompanyUnitSectorEntity> builder)
    {
        builder.ToTable("CompanyUnitSectors", "identity");
        builder.HasKey(link => new { link.UnitId, link.SectorId });
        builder.Property(link => link.TenantId).IsRequired();
        builder.HasOne<CompanyUnitEntity>().WithMany().HasForeignKey(link => link.UnitId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<CompanySectorEntity>().WithMany().HasForeignKey(link => link.SectorId).OnDelete(DeleteBehavior.Cascade);
    }
}
