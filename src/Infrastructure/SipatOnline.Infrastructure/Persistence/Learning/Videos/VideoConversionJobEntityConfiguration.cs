using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Persistence.Learning.Videos;

public sealed class VideoConversionJobEntityConfiguration : IEntityTypeConfiguration<VideoConversionJobEntity>
{
    public void Configure(EntityTypeBuilder<VideoConversionJobEntity> builder)
    {
        builder.ToTable("VideoConversionJobs", "learning");
        builder.HasKey(job => job.Id);
        builder.Property(job => job.Id).ValueGeneratedNever();
        builder.Property(job => job.Status).HasMaxLength(16).IsRequired();
        builder.Property(job => job.Error).HasMaxLength(2000);
        builder.Property(job => job.LeasedBy).HasMaxLength(VideoConversionJobEntity.LeasedByLength);
        builder.HasIndex(job => new { job.Status, job.CreatedAt });
        builder.HasIndex(job => new { job.Status, job.LeaseUntil });
    }
}
