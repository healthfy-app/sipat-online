using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SipatOnline.Infrastructure.Persistence.Learning.Distribution;

namespace SipatOnline.Infrastructure.Persistence.Learning.Participation;

public sealed class LearningProgressEntityConfiguration : IEntityTypeConfiguration<LearningProgressEntity>
{
    public void Configure(EntityTypeBuilder<LearningProgressEntity> builder)
    {
        builder.ToTable("LearningProgress", "learning", table =>
        {
            table.HasCheckConstraint(
                "CK_LearningProgress_Duration",
                "\"DurationMilliseconds\" > 0");
            table.HasCheckConstraint(
                "CK_LearningProgress_Threshold",
                "\"CompletionThresholdPercent\" BETWEEN 1 AND 100");
            table.HasCheckConstraint(
                "CK_LearningProgress_Position",
                "\"LastPlaybackPositionMilliseconds\" BETWEEN 0 AND \"DurationMilliseconds\"");
        });
        builder.HasKey(progress => progress.Id);
        builder.Property(progress => progress.Id).ValueGeneratedNever();
        builder.Property(progress => progress.WatchedRangesJson).IsRequired();
        // the company's pages add it up for everyone at once: without it, each of them opens the stretches of every person
        builder.Property(progress => progress.WatchedMilliseconds)
            .HasComputedColumnSql("learning.watched_milliseconds(\"WatchedRangesJson\")", stored: true);
        builder.Property(progress => progress.FirstStartedAt).IsRequired();
        builder.Property(progress => progress.LastAccessedAt).IsRequired();
        builder.HasOne<LearningLessonEntity>()
            .WithMany()
            .HasForeignKey(progress => progress.LessonId)
            .OnDelete(DeleteBehavior.Restrict);
        // "has anyone started this content", asked by the operation with no company filter (INF-10)
        builder.HasIndex(progress => progress.TrackId);
        builder.HasIndex(progress => new { progress.TenantId, progress.ParticipantId, progress.LessonId })
            .IsUnique();
    }
}
