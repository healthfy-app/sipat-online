using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Platform;

/// <summary>The operator says in which city a unit is, so a company shows on the map everywhere it works. Nothing changes for its people.</summary>
public sealed class ChangeUnitCity(PlatformOperatorCheck operation, IUnitPlaceStore units, AuditedChange audited, AuditLines lines)
    : IUseCase<ChangeUnitCityCommand, UnitCity>
{
    public async Task<Result<UnitCity>> HandleAsync(ChangeUnitCityCommand command, CancellationToken cancellationToken)
    {
        if (!operation.Allowed) return PlatformDirectoryErrors.CannotPlaceUnits;
        if (command.CityCode is < CityCodes.First or > CityCodes.Last) return PlatformDirectoryErrors.CityInvalid;
        var city = new UnitCity(command.CityCode, PlaceText.Clean(command.Contact), PlaceText.Clean(command.Address));
        if (!PlaceText.Fits(city.Contact, city.Address)) return PlatformDirectoryErrors.PlaceTextTooLong;

        var company = new TenantId(command.CompanyId);
        var action = city.CityCode is null ? PlatformAuditActions.UnitCityCleared : PlatformAuditActions.UnitCityChanged;
        return await audited.RunAsync(
            async token => await units.ChangeCityAsync(company, command.UnitId, city, token)
                ? Result<UnitCity>.Success(city)
                : PlatformDirectoryErrors.UnitNotFound,
            _ => lines.In(company, action, "company_unit", command.UnitId),
            cancellationToken);
    }
}
