namespace SipatOnline.Learning.Application.Reach;

/// <summary>The companies there are, for what the operation does with some of them.</summary>
public interface ICompanyDirectory
{
    /// <summary>Whether each of these is a company (a partner is not).</summary>
    Task<bool> AllExistAsync(IReadOnlyCollection<Guid> companyIds, CancellationToken cancellationToken);

    /// <summary>There is such a company, or partner, and it is active.</summary>
    Task<bool> IsActiveAsync(Guid companyId, CancellationToken cancellationToken);

    /// <summary>The name of each of these.</summary>
    Task<IReadOnlyDictionary<Guid, string>> NamesAsync(IReadOnlyCollection<Guid> companyIds, CancellationToken cancellationToken);
}
