using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Profile;

/// <summary>
/// The character a person chose in "Editar avatar": one of the library, by its name (<c>head-uniform-tone</c>, and
/// <c>-cabelo-hair</c> after it when the hair is not the one of the tone). Apart from the user, as the picture is. It
/// shows beside their name in the games ranking.
/// </summary>
public sealed partial class UserAvatarEntity
{
    public Guid UserId { get; set; }

    public Guid? TenantId { get; set; }

    public string Look { get; set; } = string.Empty;

    public DateTimeOffset UpdatedAt { get; set; }

    /// <summary>
    /// Whether this is one of the characters of the library: five heads, two uniforms, five skin tones and, for who chose
    /// one, five colours of hair. The names are the ones of the catalog of the web (learning/buddy/catalog.ts): a head
    /// that enters there enters here.
    /// </summary>
    public static bool IsLook(string? look) => look is not null && LookPattern().IsMatch(look);

    [GeneratedRegex("^(homem|mulher|sem-genero|homem-crespo|mulher-crespo-puff)-(fabrica|escritorio)-(01-claro|02-claro-moreno|03-moreno|04-escuro|05-retinto)(-cabelo-(loiro|castanho-claro|castanho|castanho-escuro|preto))?$")]
    private static partial Regex LookPattern();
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
