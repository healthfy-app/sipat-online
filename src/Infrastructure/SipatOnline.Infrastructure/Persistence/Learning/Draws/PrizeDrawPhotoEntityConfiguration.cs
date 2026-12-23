using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Persistence.Learning.Draws;

public sealed class PrizeDrawPhotoEntityConfiguration : IEntityTypeConfiguration<PrizeDrawPhotoEntity>
{
    public void Configure(EntityTypeBuilder<PrizeDrawPhotoEntity> builder)
    {
        builder.ToTable("PrizeDrawPhotos", "learning");
        builder.HasKey(photo => new { photo.DrawId, photo.Prize });
        builder.Property(photo => photo.Data).IsRequired();
        builder.Property(photo => photo.ContentType).HasMaxLength(32).IsRequired();
        builder.HasIndex(photo => photo.TenantId);
    }
}
