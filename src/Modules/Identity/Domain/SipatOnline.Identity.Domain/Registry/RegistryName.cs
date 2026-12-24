using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Domain.Registry;

/// <summary>The name of a unit or of a sector, typed or read from a sheet, with the key that says whether two names are the same one.</summary>
public sealed record RegistryName
{
    public const int MaximumLength = 100;

    private RegistryName(string value) => (Value, Key) = (value, ProfileText.CatalogKey(value));

    public string Value { get; }
    public string Key { get; }

    public static Result<RegistryName> Create(string? value)
    {
        var name = ProfileText.Tidy(value);
        return name.Length is 0 or > MaximumLength ? RegistryNameErrors.Invalid : Result<RegistryName>.Success(new RegistryName(name));
    }
}
