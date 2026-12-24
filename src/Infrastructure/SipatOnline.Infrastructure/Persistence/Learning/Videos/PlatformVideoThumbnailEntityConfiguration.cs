using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Persistence.Learning.Videos;

public sealed class PlatformVideoThumbnailEntityConfiguration : IEntityTypeConfiguration<PlatformVideoThumbnailEntity>
{
    public void Configure(EntityTypeBuilder<PlatformVideoThumbnailEntity> builder)
    {
        builder.ToTable("PlatformVideoThumbnails", "learning");
        builder.HasKey(thumbnail => thumbnail.VideoId);
        builder.Property(thumbnail => thumbnail.Data).IsRequired();
        builder.HasOne<PlatformCourseVideoEntity>()
            .WithOne()
            .HasForeignKey<PlatformVideoThumbnailEntity>(thumbnail => thumbnail.VideoId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
