using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Persistence.Learning.Distribution;

public sealed class LearningTrackRevisionEntityConfiguration : IEntityTypeConfiguration<LearningTrackRevisionEntity>
{
    public void Configure(EntityTypeBuilder<LearningTrackRevisionEntity> builder)
    {
        builder.ToTable("LearningTrackRevisions", "learning");
        builder.HasKey(revision => revision.Id);
        builder.Property(revision => revision.Id).ValueGeneratedNever();
        builder.Property(revision => revision.Status).HasMaxLength(20).IsRequired();
        builder.Property(revision => revision.CreatedAt).IsRequired();
        builder.HasOne<LearningTrackEntity>()
            .WithMany()
            .HasForeignKey(revision => revision.TrackId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(revision => new { revision.TenantId, revision.TrackId, revision.RevisionNumber })
            .IsUnique();
        builder.HasIndex(revision => new { revision.TenantId, revision.TrackId, revision.Status });
    }
}
