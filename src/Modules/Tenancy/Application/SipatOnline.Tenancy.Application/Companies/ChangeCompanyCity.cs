using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Market;

namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>
/// The operator says in which city a company is, so the operation sees its clients on the map. Nothing changes for the
/// company's people.
/// </summary>
public sealed class ChangeCompanyCity(ICurrentActor actor, ITenantContext tenantContext, ICompanySettingsStore companies, IAuditTrail audit,
    TimeProvider clock) : IUseCase<ChangeCompanyCityCommand, CompanyCity>
{
    public async Task<Result<CompanyCity>> HandleAsync(ChangeCompanyCityCommand command, CancellationToken cancellationToken)
    {
        if (!PlatformOperation.IsAsking(actor, tenantContext)) return Result<CompanyCity>.Failure(TenancyErrors.CityForbidden);
        if (command.CityCode is < MarketCompanyRules.FirstCityCode or > MarketCompanyRules.LastCityCode) return Result<CompanyCity>.Failure(TenancyErrors.CityInvalid);
        var (contact, address) = (PlaceText.Clean(command.Contact), PlaceText.Clean(command.Address));
        if (!PlaceText.Fits(contact, address)) return Result<CompanyCity>.Failure(TenancyErrors.MarketTextTooLong);
        if (await companies.FindAsync(command.CompanyId, cancellationToken) is not { } company)
            return Result<CompanyCity>.Failure(TenancyErrors.CityNotFound);

        var changed = company with { CityCode = command.CityCode, Contact = contact, Address = address };
        if (company != changed)
        {
            await audit.WriteCompanyChangeAsync(actor, company.Id, command.CityCode is null ? "tenant.city.cleared" : "tenant.city.changed", clock, cancellationToken);
            await companies.SaveAsync(changed, cancellationToken);
        }

        return Result<CompanyCity>.Success(new CompanyCity(command.CityCode, contact, address));
    }
}
