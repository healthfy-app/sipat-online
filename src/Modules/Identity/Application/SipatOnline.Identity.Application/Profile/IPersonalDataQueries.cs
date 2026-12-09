namespace SipatOnline.Identity.Application.Profile;

/// <summary>Everything the platform keeps about someone, read across its parts.</summary>
public interface IPersonalDataQueries
{
    /// <summary>What the platform keeps about the account; null when there is no such account.</summary>
    Task<PersonalData?> OfAsync(Guid userId, DateTimeOffset generatedAt, CancellationToken cancellationToken);
}
