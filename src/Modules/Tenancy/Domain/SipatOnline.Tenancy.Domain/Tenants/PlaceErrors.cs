using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Domain.Tenants;

/// <summary>Why the place given is not taken.</summary>
public static class PlaceErrors
{
    public static DomainError CityInvalid { get; } = new("tenant.city.invalid", "Escolha uma cidade da lista.", ErrorKind.Validation);
}
