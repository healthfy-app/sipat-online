using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SipatOnline.Identity.Domain.Users;
using SipatOnline.Infrastructure.Persistence.Tenancy;

namespace SipatOnline.Infrastructure.Persistence.Identity;

public sealed class PlatformIdentityUserConfiguration : IEntityTypeConfiguration<PlatformIdentityUser>
{
    /// <summary>One account for each login of a company, and one for each login of the operation.</summary>
    public const string CompanyLoginIndex = "UX_Users_Tenant_LoginIdentifier";
    public const string OperatorLoginIndex = "UX_PlatformOperators_LoginIdentifier";

    public void Configure(EntityTypeBuilder<PlatformIdentityUser> builder)
    {
        builder.ToTable("Users", "identity");
        builder.Property(user => user.TenantId);
        builder.Property(user => user.EmployeeIdentifier).HasMaxLength(LoginIdentifier.MaximumLength).IsRequired();
        builder.Property(user => user.NormalizedEmployeeIdentifier).HasMaxLength(LoginIdentifier.MaximumLength).IsRequired();
        builder.Property(user => user.DisplayName).HasMaxLength(DisplayName.MaximumLength).IsRequired();
        builder.Property(user => user.CreatedAt).IsRequired();
        builder.Property(user => user.IsActive).IsRequired();
        builder.Property(user => user.RegistrationNumber).HasMaxLength(ProfileText.MaximumRegistrationLength);
        builder.Property(user => user.Phone).HasMaxLength(16);
        builder.Property(user => user.DisplayNameLocked).HasDefaultValue(false).IsRequired();
        builder.HasOne<CompanyUnitEntity>()
            .WithMany()
            .HasForeignKey(user => user.UnitId)
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired(false);
        builder.HasOne<CompanySectorEntity>()
            .WithMany()
            .HasForeignKey(user => user.SectorId)
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired(false);
        builder.HasIndex(user => new { user.TenantId, user.UnitId });
        builder.HasIndex(user => new { user.TenantId, user.SectorId });
        builder.HasOne<TenantEntity>()
            .WithMany()
            .HasForeignKey(user => user.TenantId)
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired(false);
        builder.HasIndex(user => new { user.TenantId, user.NormalizedEmployeeIdentifier })
            .IsUnique()
            .HasFilter("\"TenantId\" IS NOT NULL")
            .HasDatabaseName(CompanyLoginIndex);
        builder.HasIndex(user => user.NormalizedEmployeeIdentifier)
            .IsUnique()
            .HasFilter("\"TenantId\" IS NULL")
            .HasDatabaseName(OperatorLoginIndex);
    }
}
