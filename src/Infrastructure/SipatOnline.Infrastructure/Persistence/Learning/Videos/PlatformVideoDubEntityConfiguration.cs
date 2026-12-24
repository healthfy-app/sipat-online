using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Persistence.Learning.Videos;

public sealed class PlatformVideoDubEntityConfiguration : IEntityTypeConfiguration<PlatformVideoDubEntity>
{
    public void Configure(EntityTypeBuilder<PlatformVideoDubEntity> builder)
    {
        builder.ToTable("PlatformVideoDubs", "learning");
        builder.HasKey(dub => new { dub.VideoId, dub.Language });
        builder.Property(dub => dub.Language).HasMaxLength(16).IsRequired();
        builder.Property(dub => dub.Status).HasMaxLength(16).IsRequired();
        builder.Property(dub => dub.Error).HasMaxLength(500);
        builder.Property(dub => dub.Speaker).HasMaxLength(200);
        builder.Property(dub => dub.Voice).HasMaxLength(16);
        builder.HasOne<PlatformCourseVideoEntity>()
            .WithMany()
            .HasForeignKey(dub => dub.VideoId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
