namespace SipatOnline.Identity.Application.Profile;

/// <summary>
/// What the platform keeps about someone, read across its parts. Not in it: the likes they gave to comments, what they
/// reported, until where they read each group, the prizes they were drawn for, and the history of what was done.
/// </summary>
public interface IPersonalDataQueries
{
    /// <summary>What the platform keeps about the account; null when there is no such account.</summary>
    Task<PersonalData?> OfAsync(Guid userId, DateTimeOffset generatedAt, CancellationToken cancellationToken);
}
