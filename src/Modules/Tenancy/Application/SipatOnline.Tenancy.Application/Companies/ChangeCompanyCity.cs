using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Market;

namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>
/// The operator says in which city a company is, so the operation sees its clients on the map. Nothing changes for the
/// company's people.
/// </summary>
public sealed class ChangeCompanyCity(CompanyDesk desk) : IUseCase<ChangeCompanyCityCommand, CompanyCity>
{
    public Task<Result<CompanyCity>> HandleAsync(ChangeCompanyCityCommand command, CancellationToken cancellationToken)
    {
        var (contact, address) = (PlaceText.Clean(command.Contact), PlaceText.Clean(command.Address));
        return desk.ChangeAsync(command.CompanyId, new CompanyChange(TenancyErrors.CityForbidden, TenancyErrors.CityNotFound,
            company => company with { CityCode = command.CityCode, Contact = contact, Address = address },
            command.CityCode is null ? CompanyAuditActions.CityCleared : CompanyAuditActions.CityChanged)
        {
            Invalid = command.CityCode is < MarketCompanyRules.FirstCityCode or > MarketCompanyRules.LastCityCode ? TenancyErrors.CityInvalid
                : PlaceText.Fits(contact, address) ? null
                : TenancyErrors.MarketTextTooLong,
        }, cancellationToken).MapAsync(_ => new CompanyCity(command.CityCode, contact, address));
    }
}
