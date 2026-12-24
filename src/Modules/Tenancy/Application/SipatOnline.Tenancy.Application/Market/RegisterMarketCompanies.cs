using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Market;

/// <summary>
/// The operation brings many companies of the market at once. One that is wrong stops them all, so a list is never left
/// half in; one that is on the map already, by name and city, only gains the figures it lacked, so the same list may be
/// sent again. The ones that come in, the figures and the line of the history are one change: all of it or nothing.
/// </summary>
public sealed class RegisterMarketCompanies(OperationDesk operation, IMarketCompanyStore store, TimeProvider clock)
    : IUseCase<RegisterMarketCompaniesCommand, MarketCompaniesAdded>
{
    public async Task<Result<MarketCompaniesAdded>> HandleAsync(RegisterMarketCompaniesCommand command, CancellationToken cancellationToken)
    {
        if (!operation.IsAsking) return TenancyErrors.MarketForbidden;
        if (command.Companies.Count is 0 or > MarketCompanyRules.Batch) return TenancyErrors.MarketBatchInvalid;

        var companies = new List<MarketCompany>(command.Companies.Count);
        foreach (var item in command.Companies)
        {
            var company = MarketCompanyRules.Check(item, clock.GetUtcNow());
            if (!company.IsSuccess) return company.Error;
            companies.Add(company.Value);
        }

        return await operation.KeepAsync(
            async token => Result<MarketCompaniesAdded>.Success(await BringAsync(companies, token)),
            // a list that brought nothing new leaves no line
            (lines, brought) => brought is { Added: 0, Completed: 0 } ? [] : [lines.In(null, MarketAuditActions.ListRegistered, MarketAuditActions.Subject,
                MarketAuditActions.WholeList, $"incluídas: {brought.Added}, já estavam: {brought.Repeated}, completadas: {brought.Completed}")],
            cancellationToken);
    }

    private async Task<MarketCompaniesAdded> BringAsync(List<MarketCompany> companies, CancellationToken cancellationToken)
    {
        // the ones the map has, and then each one of the list that came before: a name twice in the list comes in once
        var seen = (await store.ThereAsync([.. companies.Select(MarketCompanyName.Of).Distinct()], cancellationToken)).ToHashSet();
        var added = companies.Where(item => seen.Add(MarketCompanyName.Of(item))).ToArray();
        await store.AddAsync(added, cancellationToken);
        var completed = added.Length < companies.Count ? await store.CompleteAsync(companies.Except(added).ToArray(), cancellationToken) : 0;
        return new MarketCompaniesAdded(added.Length, companies.Count - added.Length, completed);
    }
}
