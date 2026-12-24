using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Persistence.Learning.Draws;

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
        // up to 10 names of up to 80 letters, one per line
        builder.Property(draw => draw.PrizeNames).HasMaxLength(1000).IsRequired();
        builder.Property(draw => draw.UrnCode).HasMaxLength(19).IsRequired();
        builder.Property(draw => draw.Name).HasMaxLength(80);
        // the platform looks for the draws set ahead still waiting, of every company
        builder.HasIndex(draw => draw.Status);
        builder.HasIndex(draw => new { draw.TenantId, draw.SipatEventId });
    }
}
