using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SipatOnline.Infrastructure.Persistence.Learning.Catalog;

namespace SipatOnline.Infrastructure.Persistence.Learning.Videos;

public sealed class PlatformVideoCheckpointEntityConfiguration :
    IEntityTypeConfiguration<PlatformVideoCheckpointEntity>
{
    public void Configure(EntityTypeBuilder<PlatformVideoCheckpointEntity> builder)
    {
        builder.ToTable("PlatformVideoCheckpoints", "learning");
        builder.HasKey(checkpoint => checkpoint.Id);
        builder.HasOne(checkpoint => checkpoint.Video)
            .WithMany(video => video.Checkpoints)
            .HasForeignKey(checkpoint => checkpoint.VideoId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(checkpoint => checkpoint.Module)
            .WithMany()
            .HasForeignKey(checkpoint => checkpoint.ModuleId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<PlatformCourseEntity>()
            .WithMany()
            .HasForeignKey(checkpoint => checkpoint.CourseId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(checkpoint => new { checkpoint.VideoId, checkpoint.TimeMilliseconds });
        builder.HasIndex(checkpoint => new { checkpoint.CourseId, checkpoint.VideoId });
    }
}
