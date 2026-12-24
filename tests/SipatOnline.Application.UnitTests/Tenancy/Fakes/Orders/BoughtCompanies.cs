using SipatOnline.BuildingBlocks.Domain.Plans;
using SipatOnline.Tenancy.Application.Companies;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes.Orders;

/// <summary>The settings of whichever company was just created: on the smallest plan, with no limit and on, until somebody saves others.</summary>
internal sealed class BoughtCompanies(List<string> journal) : ICompanySettingsStore
{
    public CompanySettings? Saved { get; private set; }

    public Task<CompanySettings?> FindAsync(Guid companyId, CancellationToken cancellationToken) =>
        Task.FromResult<CompanySettings?>(Saved is { } saved && saved.Id == companyId
            ? saved
            : new CompanySettings(companyId, "nova", CompanyPlan.Bronze, null, Avatar3dDisabled: false, IsActive: true));

    public Task<CompanySettings?> HoldAsync(Guid companyId, CancellationToken cancellationToken) => FindAsync(companyId, cancellationToken);

    public Task SaveAsync(CompanySettings settings, CancellationToken cancellationToken)
    {
        Saved = settings;
        journal.Add("settings");
        return Task.CompletedTask;
    }
}
