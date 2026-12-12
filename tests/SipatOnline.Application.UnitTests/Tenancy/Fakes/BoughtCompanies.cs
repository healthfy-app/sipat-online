using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.Tenancy.Application.Companies;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes;

/// <summary>The settings of whichever company was just created: on the smallest plan and with no limit, until the purchase sets them.</summary>
internal sealed class BoughtCompanies(List<string> journal) : ICompanySettingsStore
{
    public CompanySettings? Saved { get; private set; }

    public Task<CompanySettings?> FindAsync(Guid companyId, CancellationToken cancellationToken) =>
        Task.FromResult<CompanySettings?>(new CompanySettings(companyId, "nova", CompanyPlan.Bronze, null, Avatar3dDisabled: false, IsActive: true));

    public Task SaveAsync(CompanySettings settings, CancellationToken cancellationToken)
    {
        Saved = settings;
        journal.Add("settings");
        return Task.CompletedTask;
    }
}
