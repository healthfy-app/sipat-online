using SipatOnline.Identity.Domain.Registry;

namespace SipatOnline.Identity.Application.Import;

/// <summary>The units (or sectors) of the company. A name it does not have is added; one that was deactivated comes back.</summary>
public sealed class ImportCatalog(IReadOnlyList<CatalogEntry> entries)
{
    private readonly Dictionary<string, CatalogEntry> byKey = entries.ToDictionary(entry => entry.NameKey, StringComparer.Ordinal);
    private readonly List<CatalogAddition> added = [];

    /// <summary>What the import adds, in the order the sheet first names them.</summary>
    public IReadOnlyList<CatalogAddition> Added => added;

    /// <summary>Whether there is any in use, with what the import adds.</summary>
    public bool HasAny => added.Count > 0 || byKey.Values.Any(entry => entry.IsActive);

    /// <summary>The one the name says; null when the name is too long, or, not creating, when the company does not use it.</summary>
    /// <param name="creates">False: only what is already there and in use is found.</param>
    public Guid? Resolve(string raw, bool creates = true)
    {
        var read = RegistryName.Create(raw);
        if (!read.IsSuccess) return null;
        var (name, key) = (read.Value.Value, read.Value.Key);
        if (byKey.TryGetValue(key, out var known))
        {
            if (known.IsActive) return known.Id;
            if (!creates) return null;
            added.Add(new CatalogAddition(known.Id, name, Reactivate: true));
            byKey[key] = known with { IsActive = true };
            return known.Id;
        }

        if (!creates) return null;
        var id = Guid.NewGuid();
        added.Add(new CatalogAddition(id, name, Reactivate: false));
        byKey[key] = new CatalogEntry(id, key, IsActive: true);
        return id;
    }
}
