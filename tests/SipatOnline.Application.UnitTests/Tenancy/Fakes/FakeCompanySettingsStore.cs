using SipatOnline.Tenancy.Application.Companies;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes;

/// <summary>The companies as the store keeps them. Each save is noted in the shared journal.</summary>
internal sealed class FakeCompanySettingsStore(List<string> journal, IEnumerable<CompanySettings> companies) : ICompanySettingsStore
{
    private readonly Dictionary<Guid, CompanySettings> rows = companies.ToDictionary(company => company.Id);

    /// <summary>Whether anything asked the store for a company.</summary>
    public bool Asked { get; private set; }

    public CompanySettings Row(Guid companyId) => rows[companyId];

    public Task<CompanySettings?> FindAsync(Guid companyId, CancellationToken cancellationToken)
    {
        Asked = true;
        return Task.FromResult(rows.GetValueOrDefault(companyId));
    }

    /// <summary>What somebody else changes while this one waits for the company.</summary>
    public Action<FakeCompanySettingsStore>? WhileWaiting { get; set; }

    public Task<CompanySettings?> HoldAsync(Guid companyId, CancellationToken cancellationToken)
    {
        WhileWaiting?.Invoke(this);
        return FindAsync(companyId, cancellationToken);
    }

    public Task SaveAsync(CompanySettings settings, CancellationToken cancellationToken)
    {
        rows[settings.Id] = settings;
        journal.Add("save");
        return Task.CompletedTask;
    }
}
