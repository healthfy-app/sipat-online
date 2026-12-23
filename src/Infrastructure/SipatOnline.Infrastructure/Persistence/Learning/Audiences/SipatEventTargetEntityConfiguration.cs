using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SipatOnline.Infrastructure.Persistence.Identity;
using SipatOnline.Infrastructure.Persistence.Sipats;

namespace SipatOnline.Infrastructure.Persistence.Learning.Audiences;

public sealed class SipatEventTargetEntityConfiguration : IEntityTypeConfiguration<SipatEventTargetEntity>
{
    public void Configure(EntityTypeBuilder<SipatEventTargetEntity> builder)
    {
        builder.ToTable("SipatEventTargets", "sipats", table =>
            table.HasCheckConstraint("CK_SipatEventTargets_Names", "\"UnitId\" IS NOT NULL OR \"SectorId\" IS NOT NULL"));
        builder.HasKey(target => target.Id);
        builder.Property(target => target.Id).ValueGeneratedNever();
        builder.Property(target => target.TenantId).IsRequired();
        builder.HasOne<SipatEventEntity>().WithMany().HasForeignKey(target => target.SipatEventId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<CompanyUnitEntity>().WithMany().HasForeignKey(target => target.UnitId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<CompanySectorEntity>().WithMany().HasForeignKey(target => target.SectorId).OnDelete(DeleteBehavior.Restrict);
    }
}
