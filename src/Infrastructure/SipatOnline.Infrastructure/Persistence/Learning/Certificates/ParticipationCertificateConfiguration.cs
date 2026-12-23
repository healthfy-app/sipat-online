using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Persistence.Learning.Certificates;

public sealed class ParticipationCertificateConfiguration : IEntityTypeConfiguration<ParticipationCertificateEntity>
{
    public void Configure(EntityTypeBuilder<ParticipationCertificateEntity> builder)
    {
        builder.ToTable("ParticipationCertificates", "learning");
        builder.HasKey(item => item.Id);
        builder.HasIndex(item => new { item.TenantId, item.ParticipantId, item.SipatEventId }).IsUnique();
        // the certificates of a training, and the ones the archive has not saved yet (INF-10)
        builder.HasIndex(item => item.SipatEventId);
        builder.HasIndex(item => item.Id, "IX_ParticipationCertificates_Unarchived").HasFilter("\"ArchiveKey\" IS NULL");
        builder.Property(item => item.SnapshotJson).IsRequired();
        builder.Property(item => item.EventTitle).HasMaxLength(200).IsRequired();
        builder.Property(item => item.ArchiveKey).HasMaxLength(1024);
    }
}
