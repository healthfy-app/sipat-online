using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SipatOnline.Identity.Domain.Profile;

namespace SipatOnline.Infrastructure.Profile;

/// <summary>
/// The profile picture a person chose: a small JPEG without metadata. Apart from the user, so reading a user never
/// carries it. It is the person's, not of any one place: wherever their name shows beside a picture, it is this one.
/// </summary>
public sealed class UserPictureEntity
{
    public Guid UserId { get; set; }

    public Guid? TenantId { get; set; }

    public byte[] Data { get; set; } = [];

    public string Version { get; set; } = string.Empty;

    public DateTimeOffset UpdatedAt { get; set; }

    /// <summary>Where the browser asks for the picture; a new picture has a new address.</summary>
    public static string Link(Guid userId, string version) => PictureAddress.Of(userId, version);
}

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
