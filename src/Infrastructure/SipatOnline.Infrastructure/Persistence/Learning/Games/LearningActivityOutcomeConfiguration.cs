using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SipatOnline.Infrastructure.Persistence.Learning.Distribution;

namespace SipatOnline.Infrastructure.Persistence.Learning.Games;

public sealed class LearningActivityOutcomeConfiguration : IEntityTypeConfiguration<LearningActivityOutcomeEntity>
{
    public void Configure(EntityTypeBuilder<LearningActivityOutcomeEntity> builder)
    {
        builder.ToTable("LearningActivityOutcomes", "learning");
        builder.HasKey(item => new { item.TenantId, item.ParticipantId, item.RevisionId, item.ActivityId });
        builder.Property(item => item.ActivityId).HasMaxLength(100);
        builder.Property(item => item.Outcome).HasMaxLength(20).IsRequired();
        builder.HasIndex(item => item.GameModuleId);
        builder.HasOne<LearningTrackRevisionEntity>().WithMany().HasForeignKey(item => item.RevisionId).OnDelete(DeleteBehavior.Restrict);
    }
}
