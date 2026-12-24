using SipatOnline.Tenancy.Domain.Letters;

namespace SipatOnline.Tenancy.Application.Letters;

/// <summary>Where the letters to the companies are kept.</summary>
public interface ICompanyLetterStore
{
    /// <summary>The company a letter is to go to: a client, or one of the market. Null when it is neither, or is not there any more.</summary>
    Task<LetterCompany?> CompanyAsync(Guid id, CancellationToken cancellationToken);

    Task AddAsync(CompanyLetter letter, CancellationToken cancellationToken);

    Task<CompanyLetter?> FindAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>The last letter to each company that had one.</summary>
    Task<IReadOnlyList<LastLetter>> LastAsync(CancellationToken cancellationToken);
}
