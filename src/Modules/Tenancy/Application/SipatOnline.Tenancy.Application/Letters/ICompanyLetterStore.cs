namespace SipatOnline.Tenancy.Application.Letters;

/// <summary>Where the letters to the companies are kept.</summary>
public interface ICompanyLetterStore
{
    Task AddAsync(CompanyLetter letter, CancellationToken cancellationToken);

    Task<CompanyLetter?> FindAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>The last letter to each company that had one.</summary>
    Task<IReadOnlyList<LastLetter>> LastAsync(CancellationToken cancellationToken);
}
