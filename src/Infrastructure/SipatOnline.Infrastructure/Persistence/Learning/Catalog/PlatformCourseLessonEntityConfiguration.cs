using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Infrastructure.Persistence.Learning.Catalog;

public sealed class PlatformCourseLessonEntityConfiguration :
    IEntityTypeConfiguration<PlatformCourseLessonEntity>
{
    public void Configure(EntityTypeBuilder<PlatformCourseLessonEntity> builder)
    {
        builder.ToTable("PlatformCourseLessons", "learning");
        builder.HasKey(lesson => lesson.Id);
        builder.Property(lesson => lesson.Id).ValueGeneratedNever();
        builder.Property(lesson => lesson.Title).HasMaxLength(CourseTitle.MaximumLength).IsRequired();
        builder.Property(lesson => lesson.Description).HasMaxLength(CourseDescription.MaximumLength);
        builder.Property(lesson => lesson.Subject).HasMaxLength(ProgramLimits.MaximumSubjectLength);
        builder.HasOne(lesson => lesson.Course)
            .WithMany(course => course.Lessons)
            .HasForeignKey(lesson => lesson.CourseId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(lesson => new { lesson.CourseId, lesson.Position });
    }
}
