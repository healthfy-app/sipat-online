using SipatOnline.Learning.Application.CompanyCertificates;

namespace SipatOnline.Learning.Infrastructure.Certificates.Archive;

/// <summary>The names inside the .zip: a folder for each unit, each PDF by its person and training, none twice.</summary>
public sealed class CertificateZipNames
{
    private const int Maximum = 120;

    private readonly HashSet<string> used = new(StringComparer.OrdinalIgnoreCase);

    public string Of(CertificateZipEntry entry)
    {
        var name = $"{Clean(entry.Unit ?? "Sem unidade")}/{Clean($"{entry.DisplayName} - {entry.EventTitle}")}";
        return used.Add(name) ? $"{name}.pdf" : $"{name} - {entry.Id.ToString("N")[..8]}.pdf";
    }

    private static string Clean(string text)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var clean = new string(text.Select(character => invalid.Contains(character) || character is '/' or '\\' or ':' ? '-' : character).ToArray()).Trim();
        return clean.Length > Maximum ? clean[..Maximum].Trim() : clean;
    }
}
