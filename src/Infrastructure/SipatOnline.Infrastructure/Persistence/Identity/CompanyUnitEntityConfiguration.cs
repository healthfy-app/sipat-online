using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Identity.Domain.Registry;
using SipatOnline.Infrastructure.Persistence.Tenancy;

namespace SipatOnline.Infrastructure.Persistence.Identity;

public sealed class CompanyUnitEntityConfiguration : IEntityTypeConfiguration<CompanyUnitEntity>
{
    public void Configure(EntityTypeBuilder<CompanyUnitEntity> builder)
    {
        builder.ToTable("CompanyUnits", "identity");
        builder.HasKey(unit => unit.Id);
        builder.Property(unit => unit.Id).ValueGeneratedNever();
        builder.Property(unit => unit.Name).HasMaxLength(RegistryName.MaximumLength).IsRequired();
        builder.Property(unit => unit.Contact).HasMaxLength(PlaceText.ContactLength);
        builder.Property(unit => unit.Address).HasMaxLength(PlaceText.AddressLength);
        builder.Property(unit => unit.NameKey).HasMaxLength(RegistryName.MaximumLength).IsRequired();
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
