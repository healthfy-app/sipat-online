using System.Text.RegularExpressions;

namespace SipatOnline.Identity.Domain.Profile;

/// <summary>
/// The character a person makes to stand for them. The web writes each one as a name (learning/buddy/look.ts): <c>v2-</c>
/// and, one after the other, the place of what was chosen in each of its lists. Here a name is only asked whether it is
/// one: what each place means is of the web, which puts the usual one where it does not know the choice. The names of the
/// characters there were before, <c>head-uniform-tone</c> and maybe <c>-cabelo-hair</c>, are still good, for who chose
/// one of them.
/// </summary>
public static partial class AvatarLooks
{
    /// <summary>Whether this is the name of a character.</summary>
    public static bool IsLook(string? look) => look is not null && LookPattern().IsMatch(look);

    [GeneratedRegex("^(v2-[0-9a-z]{36,80}|(homem|mulher|sem-genero|homem-crespo|mulher-crespo-puff)-(fabrica|escritorio)-(01-claro|02-claro-moreno|03-moreno|04-escuro|05-retinto)(-cabelo-(loiro|castanho-claro|castanho|castanho-escuro|preto))?)\\z")]
    private static partial Regex LookPattern();
}
