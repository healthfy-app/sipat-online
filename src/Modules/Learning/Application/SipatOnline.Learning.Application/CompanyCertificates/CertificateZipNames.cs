using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.CompanyCertificates;

/// <summary>The names inside the .zip: a folder for each unit, each PDF by its person and training, none twice.</summary>
public sealed class CertificateZipNames
{
    private const int Maximum = 120;

    /// <summary>What Windows, where most of them are opened, takes in no name; the server runs on Linux, which would let them through.</summary>
    private const string Forbidden = "<>:\"/\\|?*";

    private readonly HashSet<string> used = new(StringComparer.OrdinalIgnoreCase);

    public string Of(CertificateZipEntry entry)
    {
        var name = $"{Clean(entry.Unit ?? "Sem unidade")}/{Clean($"{entry.DisplayName} - {entry.EventTitle}")}";
        return used.Add(name) ? $"{name}.pdf" : $"{name} - {entry.Id.ToString("N")[..8]}.pdf";
    }

    private static string Clean(string text)
    {
        var clean = new string(text.Select(character => char.IsControl(character) || Forbidden.Contains(character) ? '-' : character).ToArray()).Trim();
        // nor does it take a name that ends in a dot, or none at all
        return clean.UpTo(Maximum).TrimEnd(' ', '.') is { Length: > 0 } name ? name : "-";
    }
}
