using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Persistence.Learning.Videos;

public sealed class PlatformVideoCaptionEntityConfiguration : IEntityTypeConfiguration<PlatformVideoCaptionEntity>
{
    public void Configure(EntityTypeBuilder<PlatformVideoCaptionEntity> builder)
    {
        builder.ToTable("PlatformVideoCaptions", "learning");
        builder.HasKey(caption => new { caption.VideoId, caption.Language });
        builder.Property(caption => caption.Language).HasMaxLength(16).IsRequired();
        builder.Property(caption => caption.Status).HasMaxLength(16).IsRequired();
        builder.Property(caption => caption.Error).HasMaxLength(500);
        builder.Property(caption => caption.Engine).HasMaxLength(80);
        builder.HasOne<PlatformCourseVideoEntity>()
            .WithMany()
            .HasForeignKey(caption => caption.VideoId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
