using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Persistence.Learning.Participation;

public sealed class PlaybackQualitySessionEntityConfiguration : IEntityTypeConfiguration<PlaybackQualitySessionEntity>
{
    public void Configure(EntityTypeBuilder<PlaybackQualitySessionEntity> builder)
    {
        builder.ToTable("PlaybackQualitySessions", "learning");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).ValueGeneratedNever();
        builder.Property(item => item.ErrorKind).HasMaxLength(16);
        builder.Property(item => item.Quality).HasMaxLength(16).IsRequired();
        builder.Property(item => item.ConnectionType).HasMaxLength(16);
        builder.Property(item => item.Device).HasMaxLength(16).IsRequired();
        builder.Property(item => item.Delivery).HasMaxLength(16);
        builder.Property(item => item.FallbackReason).HasMaxLength(16);
        builder.HasIndex(item => new { item.TenantId, item.SipatEventId });
        builder.HasIndex(item => item.StartedAt);
    }
}
