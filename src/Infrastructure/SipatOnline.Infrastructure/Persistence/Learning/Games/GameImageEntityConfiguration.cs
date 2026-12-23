using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Persistence.Learning.Games;

public sealed class GameImageEntityConfiguration : IEntityTypeConfiguration<GameImageEntity>
{
    public void Configure(EntityTypeBuilder<GameImageEntity> builder)
    {
        builder.ToTable("GameImages", "learning");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).ValueGeneratedNever();
        builder.Property(item => item.ContentType).HasMaxLength(50).IsRequired();
        builder.Property(item => item.Data).IsRequired();
    }
}
