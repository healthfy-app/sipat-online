namespace SipatOnline.Identity.Application.Registry;

/// <summary>A unit or a sector of the company as it is kept.</summary>
public sealed record RegistryEntry(Guid Id, string Name, string NameKey, bool IsActive);
