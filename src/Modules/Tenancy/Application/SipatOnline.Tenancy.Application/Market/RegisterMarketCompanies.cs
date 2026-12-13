using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;

namespace SipatOnline.Tenancy.Application.Market;

/// <summary>
/// The operation brings many companies of the market at once. One that is wrong stops them all, so a list is never left
/// half in; one that is on the map already, by name and city, only gains the figures it lacked, so the same list may be
/// sent again.
/// </summary>
public sealed class RegisterMarketCompanies(ICurrentActor actor, ITenantContext tenantContext, IMarketCompanyStore store, TimeProvider clock)
    : IUseCase<RegisterMarketCompaniesCommand, MarketCompaniesAdded>
{
    public async Task<Result<MarketCompaniesAdded>> HandleAsync(RegisterMarketCompaniesCommand command, CancellationToken cancellationToken)
    {
        if (!PlatformOperation.IsAsking(actor, tenantContext)) return Result<MarketCompaniesAdded>.Failure(TenancyErrors.MarketForbidden);
        if (command.Companies.Count is 0 or > MarketCompanyRules.Batch) return Result<MarketCompaniesAdded>.Failure(TenancyErrors.MarketBatchInvalid);

        var companies = new List<MarketCompany>(command.Companies.Count);
        foreach (var item in command.Companies)
        {
            var company = MarketCompanyRules.Check(item, clock.GetUtcNow());
            if (!company.IsSuccess) return Result<MarketCompaniesAdded>.Failure(company.Error);
            companies.Add(company.Value);
        }

        var there = await store.NamesInAsync(companies.Select(item => item.CityCode).Distinct().ToArray(), cancellationToken);
        var seen = there.Select(item => Key(item.Name, item.CityCode)).ToHashSet();
        var added = companies.Where(item => seen.Add(Key(item.Name, item.CityCode))).ToArray();
        await store.AddAsync(added, cancellationToken);
        var completed = added.Length < companies.Count ? await store.CompleteAsync(companies.Except(added).ToArray(), cancellationToken) : 0;
        return Result<MarketCompaniesAdded>.Success(new MarketCompaniesAdded(added.Length, companies.Count - added.Length, completed));
    }

    private static string Key(string name, int cityCode) => $"{cityCode}:{name.ToUpperInvariant()}";
}
