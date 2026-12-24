using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;

namespace SipatOnline.Tenancy.Application.Entries;

/// <summary>
/// What the door does to a company of the site that it opened: turns it on or off, and gives it its first thirty days. Each
/// change is saved with the line of who made it, inside the transaction of whoever calls.
/// </summary>
public sealed class CompanySwitch(ICompanySettingsStore companies, AccessDates dates, AuditedChange audited, TimeProvider clock)
{
    /// <summary>The company on or off, with its date as it is; one already as asked changes nothing.</summary>
    public async Task TurnAsync(Guid companyId, bool isOn, string actor, CancellationToken cancellationToken)
    {
        if (await companies.FindAsync(companyId, cancellationToken) is not { } company || company.IsActive == isOn) return;
        await audited.RunAsync(
            async token =>
            {
                await companies.SaveAsync(company with { IsActive = isOn }, token);
                return Done.Success;
            },
            _ => CompanyLine.Of(actor, companyId, isOn ? CompanyAuditActions.Reactivated : CompanyAuditActions.Deactivated, clock.GetUtcNow()),
            cancellationToken);
    }

    /// <summary>The thirty days of a company let in for the first time; one that has a date already keeps it.</summary>
    public Task FirstDaysAsync(Guid companyId, string actor, CancellationToken cancellationToken) =>
        dates.FirstDaysAsync(companyId, actor, cancellationToken);
}
