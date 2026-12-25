using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Infrastructure.Persistence.Learning.Catalog;

public sealed class PlatformCourseEntityConfiguration : IEntityTypeConfiguration<PlatformCourseEntity>
{
    public void Configure(EntityTypeBuilder<PlatformCourseEntity> builder)
    {
        builder.ToTable("PlatformCourses", "learning");
        builder.HasKey(course => course.Id);
        builder.Property(course => course.Title).HasMaxLength(CourseTitle.MaximumLength).IsRequired();
        builder.Property(course => course.Description).HasMaxLength(CourseDescription.MaximumLength);
        builder.Property(course => course.CreatedAt).IsRequired();
        builder.Property(course => course.Status).HasDefaultValue(0).IsRequired();
        builder.Property(course => course.GamificationEnabled).HasDefaultValue(false).IsRequired();
        builder.Property(course => course.GameType).HasDefaultValue(0).IsRequired();
        builder.Property(course => course.CoverContentType).HasMaxLength(50);
        builder.Property(course => course.IsReadySipat).HasDefaultValue(false).IsRequired();
        builder.Property(course => course.OpensByDay).HasDefaultValue(false).IsRequired();
        builder.HasIndex(course => course.CreatedAt);
        builder.HasIndex(course => course.TenantId);
        // the trainings of a category that is deleted stay, in none
        builder.HasOne<CourseCategoryEntity>().WithMany().HasForeignKey(course => course.CategoryId).OnDelete(DeleteBehavior.SetNull);
    }
}
