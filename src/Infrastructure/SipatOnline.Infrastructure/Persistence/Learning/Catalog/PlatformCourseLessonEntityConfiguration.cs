using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Persistence.Learning.Catalog;

public sealed class PlatformCourseLessonEntityConfiguration :
    IEntityTypeConfiguration<PlatformCourseLessonEntity>
{
    public void Configure(EntityTypeBuilder<PlatformCourseLessonEntity> builder)
    {
        builder.ToTable("PlatformCourseLessons", "learning");
        builder.HasKey(lesson => lesson.Id);
        builder.Property(lesson => lesson.Id).ValueGeneratedNever();
        builder.Property(lesson => lesson.Title).HasMaxLength(200).IsRequired();
        builder.Property(lesson => lesson.Description).HasMaxLength(2000);
        builder.Property(lesson => lesson.Subject).HasMaxLength(120);
        builder.HasOne(lesson => lesson.Course)
            .WithMany(course => course.Lessons)
            .HasForeignKey(lesson => lesson.CourseId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(lesson => new { lesson.CourseId, lesson.Position });
    }
}
