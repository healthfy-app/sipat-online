using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Persistence.Learning.Videos;

public sealed class VideoSubjectLinkEntityConfiguration : IEntityTypeConfiguration<VideoSubjectLinkEntity>
{
    public void Configure(EntityTypeBuilder<VideoSubjectLinkEntity> builder)
    {
        builder.ToTable("VideoSubjectLinks", "learning");
        builder.HasKey(item => new { item.SubjectId, item.VideoId });
        builder.HasIndex(item => item.VideoId);
    }
}
