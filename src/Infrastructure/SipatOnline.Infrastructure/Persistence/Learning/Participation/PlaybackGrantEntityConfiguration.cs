using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Persistence.Learning.Participation;

public sealed class PlaybackGrantEntityConfiguration : IEntityTypeConfiguration<PlaybackGrantEntity>
{
    public void Configure(EntityTypeBuilder<PlaybackGrantEntity> builder)
    {
        builder.ToTable("PlaybackGrants", "learning");
        builder.HasKey(grant => grant.Id);
        builder.Property(grant => grant.Id).ValueGeneratedNever();
        builder.Property(grant => grant.WatchedRangesJson).IsRequired();
        builder.HasIndex(grant => grant.ExpiresAt);
    }
}
