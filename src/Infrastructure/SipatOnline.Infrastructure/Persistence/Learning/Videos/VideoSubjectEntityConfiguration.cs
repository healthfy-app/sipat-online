using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Persistence.Learning.Videos;

public sealed class VideoSubjectEntityConfiguration : IEntityTypeConfiguration<VideoSubjectEntity>
{
    public void Configure(EntityTypeBuilder<VideoSubjectEntity> builder)
    {
        builder.ToTable("VideoSubjects", "learning");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).ValueGeneratedNever();
        builder.Property(item => item.Name).HasMaxLength(200).IsRequired();
    }
}
