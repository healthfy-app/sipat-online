using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Persistence.Learning.Videos;

public sealed class PlatformVideoCastEntityConfiguration : IEntityTypeConfiguration<PlatformVideoCastEntity>
{
    public void Configure(EntityTypeBuilder<PlatformVideoCastEntity> builder)
    {
        builder.ToTable("PlatformVideoCasts", "learning");
        builder.HasKey(cast => cast.VideoId);
        builder.Property(cast => cast.PeopleJson).IsRequired();
        builder.Property(cast => cast.TurnsJson).IsRequired();
        builder.HasOne<PlatformCourseVideoEntity>()
            .WithOne()
            .HasForeignKey<PlatformVideoCastEntity>(cast => cast.VideoId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
