using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Profile;

/// <summary>
/// The character a person chose in "Editar avatar": one of the library, by its name
/// (<see cref="SipatOnline.Identity.Application.Profile.AvatarLooks"/>). Apart from the user, as the picture is. It shows
/// beside their name in the games ranking.
/// </summary>
public sealed class UserAvatarEntity
{
    public Guid UserId { get; set; }

    public Guid? TenantId { get; set; }

    public string Look { get; set; } = string.Empty;

    public DateTimeOffset UpdatedAt { get; set; }
}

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
