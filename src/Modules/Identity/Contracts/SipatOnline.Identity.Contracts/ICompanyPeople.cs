namespace SipatOnline.Identity.Contracts;

/// <summary>
/// The people of companies and of partners, for the pages that speak of many of them at once. Only the ones asked for are
/// read, whichever company the request is of: who may ask for them is up to who asks.
/// </summary>
public interface ICompanyPeople
{
    /// <summary>How many can sign in at each of these companies or partners. One where nobody can is not in the answer.</summary>
    Task<IReadOnlyDictionary<Guid, PeopleCount>> CountAsync(IReadOnlyCollection<Guid> companies, CancellationToken cancellationToken);

    /// <summary>The managers counted at this partner, by name.</summary>
    Task<IReadOnlyList<AccountContact>> ManagersAsync(Guid partner, CancellationToken cancellationToken);

    /// <summary>The first account ever opened at each of them: of a partner that asked on the site, who asked.</summary>
    Task<IReadOnlyDictionary<Guid, AccountContact>> FirstAsync(IReadOnlyCollection<Guid> companies, CancellationToken cancellationToken);

    /// <summary>A stretch of the people of these companies, in the order asked (by name inside it), and how many there are in all.</summary>
    Task<PeopleFound> FindAsync(PeopleSearch search, CancellationToken cancellationToken);
}
