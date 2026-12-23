using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Persistence.Learning.Draws;

public sealed class PrizeDrawEntryEntityConfiguration : IEntityTypeConfiguration<PrizeDrawEntryEntity>
{
    public void Configure(EntityTypeBuilder<PrizeDrawEntryEntity> builder)
    {
        builder.ToTable("PrizeDrawEntries", "learning");
        builder.HasKey(entry => new { entry.DrawId, entry.ParticipantId });
        builder.HasIndex(entry => entry.TenantId);
    }
}
