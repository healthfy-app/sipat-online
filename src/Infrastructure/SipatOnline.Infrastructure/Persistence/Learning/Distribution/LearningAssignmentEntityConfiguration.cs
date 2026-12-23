using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Persistence.Learning.Distribution;

public sealed class LearningAssignmentEntityConfiguration : IEntityTypeConfiguration<LearningAssignmentEntity>
{
    public void Configure(EntityTypeBuilder<LearningAssignmentEntity> builder)
    {
        builder.ToTable("LearningAssignments", "learning");
        builder.HasKey(assignment => assignment.Id);
        builder.Property(assignment => assignment.Id).ValueGeneratedNever();
        builder.Property(assignment => assignment.AssignedAt).IsRequired();
        builder.HasOne<LearningTrackEntity>()
            .WithMany()
            .HasForeignKey(assignment => assignment.TrackId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(assignment => new
        {
            assignment.TenantId,
            assignment.ParticipantId,
            assignment.TrackId
        })
            .IsUnique()
            .HasFilter("\"RevokedAt\" IS NULL");
        builder.HasIndex(assignment => new
        {
            assignment.TenantId,
            assignment.ParticipantId,
            assignment.RevokedAt
        });
    }
}
