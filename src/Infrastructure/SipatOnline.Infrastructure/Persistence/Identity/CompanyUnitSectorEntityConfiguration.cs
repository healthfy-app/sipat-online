using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Persistence.Identity;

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
