using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Persistence.Learning.Catalog;

public sealed class PlatformCourseVideoLinkEntityConfiguration :
    IEntityTypeConfiguration<PlatformCourseVideoLinkEntity>
{
    public void Configure(EntityTypeBuilder<PlatformCourseVideoLinkEntity> builder)
    {
        builder.ToTable("PlatformCourseVideoLinks", "learning");
        builder.HasKey(link => new { link.CourseId, link.VideoId });
        builder.HasOne(link => link.Course)
            .WithMany(course => course.VideoLinks)
            .HasForeignKey(link => link.CourseId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(link => link.Video)
            .WithMany(video => video.CourseLinks)
            .HasForeignKey(link => link.VideoId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(link => link.TitleOverride).HasMaxLength(200);
        builder.HasOne<PlatformCourseLessonEntity>()
            .WithMany()
            .HasForeignKey(link => link.LessonId)
            .OnDelete(DeleteBehavior.SetNull);
        builder.HasIndex(link => new { link.CourseId, link.Position });
    }
}
