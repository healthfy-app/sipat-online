using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Infrastructure.Persistence.Learning.Videos;

public sealed class PlatformCourseVideoEntityConfiguration :
    IEntityTypeConfiguration<PlatformCourseVideoEntity>
{
    public void Configure(EntityTypeBuilder<PlatformCourseVideoEntity> builder)
    {
        builder.ToTable("PlatformCourseVideos", "learning");
        builder.HasKey(video => video.Id);
        builder.Property(video => video.Title).HasMaxLength(VideoTitle.MaximumLength).IsRequired();
        builder.Property(video => video.ContentType).HasMaxLength(100).IsRequired();
        builder.Property(video => video.SizeBytes).IsRequired();
        builder.Property(video => video.DurationMilliseconds).IsRequired();
        builder.Property(video => video.CreatedAt).IsRequired();
        builder.Property(video => video.Status).HasMaxLength(16).IsRequired().HasDefaultValue("Ready");
        builder.Property(video => video.ProcessingError).HasMaxLength(500);
        builder.Property(video => video.HasSd480).IsRequired().HasDefaultValue(false);
        builder.Property(video => video.HasFhd1080).IsRequired().HasDefaultValue(false);
        builder.Property(video => video.Provider).HasMaxLength(16).IsRequired().HasDefaultValue("Sipat");
        builder.Property(video => video.ExternalId).HasMaxLength(ExternalVideoLink.MaximumIdLength);
        builder.Property(video => video.ThumbnailContentType).HasMaxLength(50);
        builder.HasIndex(video => video.CreatedAt);
        builder.HasIndex(video => video.OwnerTenantId);
        builder.HasIndex(video => new { video.Provider, video.ExternalId })
            .IsUnique()
            .HasFilter("\"ExternalId\" IS NOT NULL");
    }
}
