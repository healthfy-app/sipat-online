using System.Text.RegularExpressions;

namespace SipatOnline.Identity.Application.Profile;

/// <summary>
/// The characters of the library a person may choose: five heads, two uniforms, five skin tones and, for who chose one,
/// five colours of hair. A look is named <c>head-uniform-tone</c>, with <c>-cabelo-hair</c> after it when the hair is not
/// the one of the tone. The names are the ones of the catalog of the web (learning/buddy/catalog.ts): a head that enters
/// there enters here.
/// </summary>
public static partial class AvatarLooks
{
    /// <summary>Whether this is one of the characters of the library.</summary>
    public static bool IsLook(string? look) => look is not null && LookPattern().IsMatch(look);

    [GeneratedRegex("^(homem|mulher|sem-genero|homem-crespo|mulher-crespo-puff)-(fabrica|escritorio)-(01-claro|02-claro-moreno|03-moreno|04-escuro|05-retinto)(-cabelo-(loiro|castanho-claro|castanho|castanho-escuro|preto))?$")]
    private static partial Regex LookPattern();
}
