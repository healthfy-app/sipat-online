using SipatOnline.Tenancy.Application.Letters;
using SipatOnline.Tenancy.Domain.Letters;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes;

/// <summary>The letters in memory, and the companies they may go to.</summary>
internal sealed class FakeCompanyLetterStore(List<string> journal, IReadOnlyDictionary<Guid, LetterCompany> companies) : ICompanyLetterStore
{
    public List<CompanyLetter> Kept { get; } = [];

    public Task<LetterCompany?> CompanyAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(companies.GetValueOrDefault(id));

    public Task AddAsync(CompanyLetter letter, CancellationToken cancellationToken)
    {
        journal.Add("letter");
        Kept.Add(letter);
        return Task.CompletedTask;
    }

    public Task<CompanyLetter?> FindAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(Kept.SingleOrDefault(letter => letter.Id == id));

    public Task<IReadOnlyList<LastLetter>> LastAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
}
