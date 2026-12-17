using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Learning.Draws;

public sealed class PrizeDrawEntityConfiguration : IEntityTypeConfiguration<PrizeDrawEntity>
{
    public void Configure(EntityTypeBuilder<PrizeDrawEntity> builder)
    {
        builder.ToTable("PrizeDraws", "learning");
        builder.HasKey(draw => draw.Id);
        builder.Property(draw => draw.Id).ValueGeneratedNever();
        // up to 100 units: 37 characters each
        builder.Property(draw => draw.UnitIds).HasMaxLength(3700).IsRequired();
        builder.Property(draw => draw.CreatedBy).HasMaxLength(64).IsRequired();
        builder.HasIndex(draw => new { draw.TenantId, draw.SipatEventId });
    }
}
