using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Persistence.Identity;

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
