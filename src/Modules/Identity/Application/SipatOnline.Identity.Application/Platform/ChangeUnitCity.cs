using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Platform;

/// <summary>The operator says in which city a unit is, so a company shows on the map everywhere it works. Nothing changes for its people.</summary>
public sealed class ChangeUnitCity(PlatformOperatorCheck operation, IUnitPlaceStore units, IAuditTrail audit, TimeProvider clock)
    : IUseCase<ChangeUnitCityCommand, UnitCity>
{
    public async Task<Result<UnitCity>> HandleAsync(ChangeUnitCityCommand command, CancellationToken cancellationToken)
    {
        if (!operation.Allowed) return Result<UnitCity>.Failure(PlatformDirectoryErrors.CannotPlaceUnits);
        if (command.CityCode is < CityCodes.First or > CityCodes.Last) return Result<UnitCity>.Failure(PlatformDirectoryErrors.CityInvalid);

        var city = new UnitCity(command.CityCode, PlaceText.Clean(command.Contact), PlaceText.Clean(command.Address));
        if (!PlaceText.Fits(city.Contact, city.Address)) return Result<UnitCity>.Failure(PlatformDirectoryErrors.PlaceTextTooLong);

        // written before the save, so that the record and the change go to the database together
        await audit.WriteAsync(new AuditRecord(operation.ActorId ?? AuditActors.System, new TenantId(command.CompanyId),
            command.CityCode is null ? "company.unit.city.cleared" : "company.unit.city.changed", "company_unit", command.UnitId.ToString("D"), clock.GetUtcNow()),
            cancellationToken);
        return await units.ChangeCityAsync(command.CompanyId, command.UnitId, city, cancellationToken)
            ? Result<UnitCity>.Success(city)
            : Result<UnitCity>.Failure(PlatformDirectoryErrors.UnitNotFound);
    }
}
