using SipatOnline.Tenancy.Application.Appearance;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes;

/// <summary>The companies' looks. Saving notes "save" in the journal it shares with the audit, and keeps the change.</summary>
internal sealed class FakeCompanyAppearanceStore(List<string> journal, params CompanyAppearance[] companies) : ICompanyAppearanceStore
{
    public List<CompanyAppearanceChange> Saved { get; } = [];

    public Task<CompanyAppearance?> FindAsync(Guid companyId, CancellationToken cancellationToken) =>
        Task.FromResult(companies.FirstOrDefault(company => company.Id == companyId));

    public Task SaveAsync(CompanyAppearanceChange change, CancellationToken cancellationToken)
    {
        journal.Add("save");
        Saved.Add(change);
        return Task.CompletedTask;
    }
}
