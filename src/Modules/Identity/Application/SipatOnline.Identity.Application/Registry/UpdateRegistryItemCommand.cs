using SipatOnline.Identity.Domain.Registry;

namespace SipatOnline.Identity.Application.Registry;

/// <summary>A null name or state is kept as it is.</summary>
public sealed record UpdateRegistryItemCommand(RegistryKind Kind, Guid Id, string? Name, bool? IsActive);
