using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SipatOnline.Infrastructure.Persistence.Sipats;
using SipatOnline.Infrastructure.Persistence.Tenancy;
using SipatOnline.Learning.Domain.Programs;
using SipatOnline.Learning.Domain.Tracks;

namespace SipatOnline.Infrastructure.Persistence.Learning.Distribution;

public sealed class LearningTrackEntityConfiguration : IEntityTypeConfiguration<LearningTrackEntity>
{
    public void Configure(EntityTypeBuilder<LearningTrackEntity> builder)
    {
        builder.ToTable("LearningTracks", "learning");
        builder.HasKey(track => track.Id);
        builder.Property(track => track.Id).ValueGeneratedNever();
        builder.Property(track => track.TenantId).IsRequired();
        builder.Property(track => track.SipatEventId).IsRequired();
        builder.Property(track => track.Title).HasMaxLength(LearningTrack.MaximumTitleLength).IsRequired();
        builder.Property(track => track.Description).HasMaxLength(LearningTrack.MaximumDescriptionLength);
        builder.Property(track => track.DayTitle).HasMaxLength(ProgramLimits.MaximumDayTitleLength);
        builder.Property(track => track.CreatedAt).IsRequired();
        builder.HasOne<SipatEventEntity>()
            .WithMany()
            .HasForeignKey(track => track.SipatEventId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TenantEntity>()
            .WithMany()
            .HasForeignKey(track => track.TenantId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(track => new { track.TenantId, track.SipatEventId, track.Title });
        builder.HasIndex(track => new { track.TenantId, track.SipatEventId, track.SourceCourseId }).IsUnique();
    }
}
