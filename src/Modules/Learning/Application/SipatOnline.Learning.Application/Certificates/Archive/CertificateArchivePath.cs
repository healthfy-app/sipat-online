using System.Globalization;
using System.Text;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Certificates.Archive;

/// <summary>
/// Where a certificate's PDF is kept: one tree per company, the way its administrator looks for it, unit by unit, sector by
/// sector, person by person, and then by the date it was issued:
/// <c>certificados/{empresa}/{unidade}/{setor}/{pessoa}-{login}/{aaaa-mm-dd}/{treinamento}-{id}.pdf</c>.
/// Someone without a unit or sector is under <c>sem-unidade</c> or <c>sem-setor</c>. The place follows the person: when the
/// HR changes their unit, sector or name, <see cref="CertificateArchiver"/> moves their certificates to the new place.
/// </summary>
public static class CertificateArchivePath
{
    public const string Root = "certificados";
    public const string NoUnit = "sem-unidade";
    public const string NoSector = "sem-setor";

    /// <param name="issuedAt">The date of the folder is the one printed on the certificate.</param>
    public static string For(string companyKey, string? unitName, string? sectorName, string personName, string login,
        DateTimeOffset issuedAt, string eventTitle, Guid certificateId) =>
        string.Join('/',
            Root,
            Slug(companyKey, "empresa"),
            unitName is null ? NoUnit : Slug(unitName, "unidade"),
            sectorName is null ? NoSector : Slug(sectorName, "setor"),
            // the login keeps two people of the same name apart
            $"{Slug(personName, "colaborador")}-{Slug(login, "login", 40)}",
            issuedAt.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            $"{Slug(eventTitle, "treinamento")}-{certificateId.ToString("N")[..8]}.pdf");

    /// <summary>"Tecnologia da Informação" → "tecnologia-da-informacao": no accents, lower case, a dash between words.</summary>
    private static string Slug(string? text, string fallback, int maximumLength = 60)
    {
        var slug = new StringBuilder();
        foreach (var character in (text ?? string.Empty).Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark) continue;
            var lower = char.ToLowerInvariant(character);
            if (lower is >= 'a' and <= 'z' or >= '0' and <= '9') slug.Append(lower);
            else if (slug.Length > 0 && slug[^1] != '-') slug.Append('-');
            if (slug.Length >= maximumLength) break;
        }

        var result = slug.ToString().Trim('-');
        return result.Length == 0 ? fallback : result;
    }
}
