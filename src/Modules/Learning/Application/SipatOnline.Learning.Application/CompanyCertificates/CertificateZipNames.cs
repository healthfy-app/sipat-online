using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.CompanyCertificates;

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
