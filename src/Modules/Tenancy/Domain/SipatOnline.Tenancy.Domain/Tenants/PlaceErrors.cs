using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Domain.Tenants;

/// <summary>Why the place given is not taken.</summary>
public static class PlaceErrors
{
    public static DomainError CityInvalid { get; } = new("tenant.city.invalid", "Escolha uma cidade da lista.", ErrorKind.Validation);

    public static DomainError TextTooLong { get; } = new("tenant.city.text_too_long",
        $"O contato pode ter até {PlaceText.ContactLength} caracteres e o endereço até {PlaceText.AddressLength}.", ErrorKind.Validation);
}
