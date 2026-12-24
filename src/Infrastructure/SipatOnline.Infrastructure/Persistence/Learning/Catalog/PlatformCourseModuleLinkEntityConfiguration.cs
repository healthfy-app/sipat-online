using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Persistence.Learning.Catalog;

public sealed class PlatformCourseModuleLinkEntityConfiguration :
    IEntityTypeConfiguration<PlatformCourseModuleLinkEntity>
{
    public void Configure(EntityTypeBuilder<PlatformCourseModuleLinkEntity> builder)
    {
        builder.ToTable("PlatformCourseModuleLinks", "learning");
        builder.HasKey(link => link.Id);
        builder.HasOne(link => link.Course)
            .WithMany(course => course.ModuleLinks)
            .HasForeignKey(link => link.CourseId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(link => link.Module)
            .WithMany()
            .HasForeignKey(link => link.ModuleId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<PlatformCourseLessonEntity>()
            .WithMany()
            .HasForeignKey(link => link.OpensLessonId)
            .OnDelete(DeleteBehavior.SetNull);
        builder.HasIndex(link => new { link.CourseId, link.Order });
    }
}
