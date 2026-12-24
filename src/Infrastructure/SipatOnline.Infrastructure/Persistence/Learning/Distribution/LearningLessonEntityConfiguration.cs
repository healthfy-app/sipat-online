using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Tracks;

namespace SipatOnline.Infrastructure.Persistence.Learning.Distribution;

public sealed class LearningLessonEntityConfiguration : IEntityTypeConfiguration<LearningLessonEntity>
{
    public void Configure(EntityTypeBuilder<LearningLessonEntity> builder)
    {
        builder.ToTable("LearningLessons", "learning", table =>
        {
            table.HasCheckConstraint(
                "CK_LearningLessons_Duration",
                "\"DurationMilliseconds\" > 0 OR (\"IsBonus\" AND \"DurationMilliseconds\" = 0)");
            table.HasCheckConstraint(
                "CK_LearningLessons_Position",
                "\"Position\" > 0");
        });
        builder.HasKey(lesson => lesson.Id);
        builder.Property(lesson => lesson.Id).ValueGeneratedNever();
        builder.Property(lesson => lesson.Title).HasMaxLength(LearningLesson.MaximumTitleLength).IsRequired();
        builder.Property(lesson => lesson.Description).HasMaxLength(LearningLesson.MaximumDescriptionLength);
        builder.Property(lesson => lesson.SectionTitle).HasMaxLength(CourseTitle.MaximumLength);
        builder.Property(lesson => lesson.ProviderAssetReference).HasMaxLength(LearningLesson.MaximumProviderReferenceLength).IsRequired();
        builder.HasOne<LearningTrackRevisionEntity>()
            .WithMany()
            .HasForeignKey(lesson => lesson.RevisionId)
            .OnDelete(DeleteBehavior.Restrict);
        // the lessons that play a video of the library, and the ones of a content (INF-10)
        builder.HasIndex(lesson => lesson.ProviderAssetReference);
        builder.HasIndex(lesson => lesson.TrackId);
        builder.HasIndex(lesson => new { lesson.TenantId, lesson.RevisionId, lesson.Position })
            .IsUnique();
    }
}
