using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SipatOnline.Infrastructure.Persistence.Tenancy;

namespace SipatOnline.Infrastructure.Persistence.Identity;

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
