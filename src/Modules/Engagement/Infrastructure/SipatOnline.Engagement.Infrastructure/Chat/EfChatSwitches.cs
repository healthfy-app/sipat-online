using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Engagement.Application.Chat;
using SipatOnline.Engagement.Application.Chat.Platform;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Tenancy;

namespace SipatOnline.Engagement.Infrastructure.Chat;

/// <summary>
/// The switches of every company, as the operation (outside any company) sees them: here the global filter lets every
/// company through, so the company is always named.
/// </summary>
public sealed class EfChatSwitches(PlatformDbContext db) : IChatSwitches
{
    public async Task<IReadOnlyList<ChatCompanySwitch>> CompaniesAsync(CompanyScope scope, CancellationToken cancellationToken)
    {
        // every company is read as the operation reads them, kept to the companies of the scope (a partner's units too)
        using var across = db.AcrossCompanies();
        var companies = await db.Tenants.Companies().AsNoTracking().Where(item => item.IsActive && (scope.Companies == null || scope.Companies.Contains(item.Id))).OrderBy(item => item.Name)
            .Select(item => new { item.Id, item.Name, item.Plan, item.ChatEnabled, item.HelpDisabled }).ToListAsync(cancellationToken);
        var units = (await db.CompanyUnits.AsNoTracking().InScope(scope).Where(item => item.IsActive).OrderBy(item => item.Name)
            .Select(item => new { item.TenantId, item.Id, item.Name, item.ChatDisabled }).ToListAsync(cancellationToken)).ToLookup(item => item.TenantId);
        return companies.Select(company =>
        {
            var plan = Enum.IsDefined(typeof(CompanyPlan), company.Plan) ? (CompanyPlan)company.Plan : CompanyPlan.Bronze;
            return new ChatCompanySwitch(company.Id, company.Name, plan.ToString(), CompanyCapabilities.For(plan).Chat, company.ChatEnabled, !company.HelpDisabled,
                units[company.Id].Select(unit => new ChatUnitSwitch(unit.Id, unit.Name, !unit.ChatDisabled)).ToArray());
        }).ToArray();
    }

    public async Task<ChatCompany?> CompanyAsync(Guid companyId, CancellationToken cancellationToken) =>
        await db.Tenants.Where(item => item.Id == companyId).Select(item => new { item.IsActive, item.Plan, item.ChatEnabled, item.HelpDisabled })
            .SingleOrDefaultAsync(cancellationToken) is { } company
            ? new ChatCompany(company.IsActive, EfChatDirectory.InPlan(company.Plan), company.ChatEnabled, company.HelpDisabled) : null;

    public Task<bool> HasUnitAsync(Guid companyId, Guid unitId, CancellationToken cancellationToken) =>
        db.CompanyUnits.OfCompany(companyId).AnyAsync(item => item.Id == unitId, cancellationToken);

    public async Task<bool> SetChatAsync(Guid companyId, bool enabled, CancellationToken cancellationToken) =>
        await db.Tenants.Where(item => item.Id == companyId && item.ChatEnabled != enabled)
            .ExecuteUpdateAsync(set => set.SetProperty(item => item.ChatEnabled, enabled), cancellationToken) > 0;

    public async Task<bool> SetHelpAsync(Guid companyId, bool enabled, CancellationToken cancellationToken) =>
        await db.Tenants.Where(item => item.Id == companyId && item.HelpDisabled == enabled)
            .ExecuteUpdateAsync(set => set.SetProperty(item => item.HelpDisabled, !enabled), cancellationToken) > 0;

    public async Task<bool> SetUnitAsync(Guid companyId, Guid unitId, bool enabled, CancellationToken cancellationToken) =>
        await db.CompanyUnits.OfCompany(companyId).Where(item => item.Id == unitId && item.ChatDisabled == enabled)
            .ExecuteUpdateAsync(set => set.SetProperty(item => item.ChatDisabled, !enabled), cancellationToken) > 0;
}
