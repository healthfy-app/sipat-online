using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Persistence.Learning.Distribution;

public sealed class LearningContentSnapshotConfiguration : IEntityTypeConfiguration<LearningContentSnapshotEntity>
{
    public void Configure(EntityTypeBuilder<LearningContentSnapshotEntity> builder)
    {
        builder.ToTable("LearningContentSnapshots", "learning");
        builder.HasKey(item => item.RevisionId);
        builder.HasOne<LearningTrackRevisionEntity>().WithMany().HasForeignKey(item => item.RevisionId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(item => item.ContentJson).IsRequired();
    }
}
