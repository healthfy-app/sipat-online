using SipatOnline.Learning.Application.Reach;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>The companies there are.</summary>
internal sealed class FakeCompanyDirectory(params (Guid Id, string Name)[] companies) : ICompanyDirectory
{
    public Task<bool> AllExistAsync(IReadOnlyCollection<Guid> companyIds, CancellationToken cancellationToken) =>
        Task.FromResult(companyIds.All(id => companies.Any(company => company.Id == id)));

    public Task<bool> IsActiveAsync(Guid companyId, CancellationToken cancellationToken) =>
        Task.FromResult(companies.Any(company => company.Id == companyId));

    public Task<IReadOnlyDictionary<Guid, string>> NamesAsync(IReadOnlyCollection<Guid> companyIds, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyDictionary<Guid, string>>(
            companies.Where(company => companyIds.Contains(company.Id)).ToDictionary(company => company.Id, company => company.Name));
}
