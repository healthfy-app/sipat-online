using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Profile;

/// <summary>
/// The character a person chose in "Editar avatar": one of the thirty of the library, by its name
/// (<c>kind-uniform-tone</c>). Apart from the user, as the picture is. It shows beside their name in the games ranking.
/// </summary>
public sealed partial class UserAvatarEntity
{
    public Guid UserId { get; set; }

    public Guid? TenantId { get; set; }

    public string Look { get; set; } = string.Empty;

    public DateTimeOffset UpdatedAt { get; set; }

    /// <summary>Whether this is one of the characters of the library: three kinds, two uniforms and five skin tones.</summary>
    public static bool IsLook(string? look) => look is not null && LookPattern().IsMatch(look);

    [GeneratedRegex("^(homem|mulher|sem-genero)-(fabrica|escritorio)-(01-claro|02-claro-moreno|03-moreno|04-escuro|05-retinto)$")]
    private static partial Regex LookPattern();
}

public sealed class UserAvatarEntityConfiguration : IEntityTypeConfiguration<UserAvatarEntity>
{
    public void Configure(EntityTypeBuilder<UserAvatarEntity> builder)
    {
        builder.ToTable("UserAvatars", "identity");
        builder.HasKey(avatar => avatar.UserId);
        builder.Property(avatar => avatar.UserId).ValueGeneratedNever();
        builder.Property(avatar => avatar.Look).HasMaxLength(48).IsRequired();
        builder.HasIndex(avatar => avatar.TenantId);
    }
}
