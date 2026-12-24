using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Domain.Registry;

/// <summary>What the name of a unit or a sector says when it cannot be kept.</summary>
public static class RegistryNameErrors
{
    public static DomainError Invalid { get; } = new("registry.name.invalid", $"O nome deve ter até {RegistryName.MaximumLength} caracteres.");
}
