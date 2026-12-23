using SipatOnline.Identity.Domain.Registry;

namespace SipatOnline.Identity.Application.Registry;

/// <summary>A unit or a sector of the company as it is kept.</summary>
public sealed record RegistryEntry(Guid Id, string Name, string NameKey, bool IsActive)
{
    /// <summary>A new one, in use.</summary>
    public static RegistryEntry New(RegistryName name) => new(Guid.NewGuid(), name.Value, name.Key, IsActive: true);
}
