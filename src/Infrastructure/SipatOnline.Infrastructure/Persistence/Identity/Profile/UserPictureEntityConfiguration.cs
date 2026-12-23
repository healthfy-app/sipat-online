using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Persistence.Identity.Profile;

public sealed class UserPictureEntityConfiguration : IEntityTypeConfiguration<UserPictureEntity>
{
    public void Configure(EntityTypeBuilder<UserPictureEntity> builder)
    {
        builder.ToTable("UserPictures", "identity");
        builder.HasKey(picture => picture.UserId);
        builder.Property(picture => picture.UserId).ValueGeneratedNever();
        builder.Property(picture => picture.Data).IsRequired();
        builder.Property(picture => picture.Version).HasMaxLength(16).IsRequired();
        builder.HasIndex(picture => picture.TenantId);
    }
}
