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
        if (await companies.FindAsync(command.CompanyId, cancellationToken) is not { } company)
            return Result<CompanyCity>.Failure(TenancyErrors.CityNotFound);

        if (company.CityCode != command.CityCode)
        {
            await audit.WriteCompanyChangeAsync(actor, company.Id, command.CityCode is null ? "tenant.city.cleared" : "tenant.city.changed", clock, cancellationToken);
            await companies.SaveAsync(company with { CityCode = command.CityCode }, cancellationToken);
        }

        return Result<CompanyCity>.Success(new CompanyCity(command.CityCode));
    }
}
