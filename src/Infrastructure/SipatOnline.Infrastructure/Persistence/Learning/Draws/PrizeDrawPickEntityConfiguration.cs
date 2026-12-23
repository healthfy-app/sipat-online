using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Persistence.Learning.Draws;

public sealed class PrizeDrawPickEntityConfiguration : IEntityTypeConfiguration<PrizeDrawPickEntity>
{
    public void Configure(EntityTypeBuilder<PrizeDrawPickEntity> builder)
    {
        builder.ToTable("PrizeDrawPicks", "learning");
        builder.HasKey(pick => new { pick.DrawId, pick.Order });
        builder.Property(pick => pick.By).HasMaxLength(64);
        builder.HasIndex(pick => pick.TenantId);
    }
}
