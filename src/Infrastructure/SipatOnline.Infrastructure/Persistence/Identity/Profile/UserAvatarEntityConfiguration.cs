using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Persistence.Identity.Profile;

public sealed class UserAvatarEntityConfiguration : IEntityTypeConfiguration<UserAvatarEntity>
{
    public void Configure(EntityTypeBuilder<UserAvatarEntity> builder)
    {
        builder.ToTable("UserAvatars", "identity");
        builder.HasKey(avatar => avatar.UserId);
        builder.Property(avatar => avatar.UserId).ValueGeneratedNever();
        // a name has at most 83 letters; those of the characters of before, which are kept as they are, at most 68
        builder.Property(avatar => avatar.Look).HasMaxLength(96).IsRequired();
        builder.HasIndex(avatar => avatar.TenantId);
    }
}
