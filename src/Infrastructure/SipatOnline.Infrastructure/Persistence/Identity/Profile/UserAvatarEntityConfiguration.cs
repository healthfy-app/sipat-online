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
        // the longest name of today has 68 letters: the head with the longest name, in the office, with a hair that is not the one of its tone
        builder.Property(avatar => avatar.Look).HasMaxLength(96).IsRequired();
        builder.HasIndex(avatar => avatar.TenantId);
    }
}
