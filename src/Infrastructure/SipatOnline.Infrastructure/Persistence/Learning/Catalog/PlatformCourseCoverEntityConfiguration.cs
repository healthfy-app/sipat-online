using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Persistence.Learning.Catalog;

public sealed class PlatformCourseCoverEntityConfiguration :
    IEntityTypeConfiguration<PlatformCourseCoverEntity>
{
    public void Configure(EntityTypeBuilder<PlatformCourseCoverEntity> builder)
    {
        builder.ToTable("PlatformCourseCovers", "learning");
        builder.HasKey(cover => cover.CourseId);
        builder.Property(cover => cover.Data).IsRequired();
        builder.HasOne<PlatformCourseEntity>()
            .WithOne()
            .HasForeignKey<PlatformCourseCoverEntity>(cover => cover.CourseId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
