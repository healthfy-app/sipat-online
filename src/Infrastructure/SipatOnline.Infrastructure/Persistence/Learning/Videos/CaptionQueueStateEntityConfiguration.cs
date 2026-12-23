using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Persistence.Learning.Videos;

public sealed class CaptionQueueStateEntityConfiguration : IEntityTypeConfiguration<CaptionQueueStateEntity>
{
    public void Configure(EntityTypeBuilder<CaptionQueueStateEntity> builder)
    {
        builder.ToTable("CaptionQueueState", "learning");
        builder.HasKey(state => state.Id);
        builder.Property(state => state.Id).ValueGeneratedNever();
    }
}
