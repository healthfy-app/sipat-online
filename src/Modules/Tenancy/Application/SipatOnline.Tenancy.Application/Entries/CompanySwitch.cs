using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;

namespace SipatOnline.Tenancy.Application.Entries;

/// <summary>
/// What the door does to a company of the site that it opened: turns it on or off, and gives it its first thirty days the day
/// it is let in for the first time. Each change is saved with the record of who made it, inside the transaction of whoever calls.
/// </summary>
public sealed class CompanySwitch(ICompanySettingsStore companies, IAuditTrail audit, TimeProvider clock)
{
    public async Task TurnAsync(Guid companyId, bool isOn, bool firstTime, string actor, CancellationToken cancellationToken)
    {
        if (await companies.FindAsync(companyId, cancellationToken) is not { } company || company.IsActive == isOn) return;
        await audit.WriteAsync(new AuditRecord(actor, new TenantId(companyId), isOn ? "tenant.reactivated" : "tenant.deactivated", "tenant",
            companyId.ToString("D"), clock.GetUtcNow()), cancellationToken);
        // turned off, the date stays as it is; let in from waiting with none, this is the day the company opens
        if (isOn && firstTime && company.AccessUntil is null)
        {
            await GiveFirstDaysAsync(company with { IsActive = true }, actor, cancellationToken);
            return;
        }

        await companies.SaveAsync(company with { IsActive = isOn }, cancellationToken);
    }

    /// <summary>The thirty days of a company let in for the first time; one that has a date already keeps it.</summary>
    public async Task FirstDaysAsync(Guid companyId, string actor, CancellationToken cancellationToken)
    {
        if (await companies.FindAsync(companyId, cancellationToken) is { AccessUntil: null } company)
            await GiveFirstDaysAsync(company, actor, cancellationToken);
    }

    /// <summary>The thirty days of a company of the site, from today, saved with the record of who gave them.</summary>
    private async Task GiveFirstDaysAsync(CompanySettings company, string actor, CancellationToken cancellationToken)
    {
        var until = CompanyAccess.FirstUntil(Brasilia.Today(clock));
        await audit.WriteAsync(new AuditRecord(actor, new TenantId(company.Id), "tenant.access_until", "tenant", company.Id.ToString("D"), clock.GetUtcNow(),
            AccessDetail.Of(company.AccessUntil, until) + " · compra"), cancellationToken);
        await companies.SaveAsync(company with { AccessUntil = until }, cancellationToken);
    }
}
