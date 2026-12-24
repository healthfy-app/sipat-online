using SipatOnline.BuildingBlocks.Domain;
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

    /// <summary>What the database says to a company it does not take, as a second demonstration of the same partner.</summary>
    public DomainError? Refusal { get; init; }

    public async Task<Result<Done>> TrySaveAsync(CompanySettings settings, CancellationToken cancellationToken)
    {
        if (Refusal is { } refusal) return refusal;
        await SaveAsync(settings, cancellationToken);
        return Done.Success;
    }
}
