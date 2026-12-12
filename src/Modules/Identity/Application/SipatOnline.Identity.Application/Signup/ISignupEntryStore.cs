namespace SipatOnline.Identity.Application.Signup;

/// <summary>
/// The saving of a request, step by step inside one transaction: the place taken in the link holds its row, so who signs
/// up by the same link at the same moment waits, and the login drawn from a name is never disputed by them.
/// </summary>
public interface ISignupEntryStore
{
    /// <summary>Takes a place, if the link still has this key, is open, in time and with room; counts a miss of the HR list with it.</summary>
    Task<bool> TakePlaceAsync(Guid linkId, string keyHash, bool missed, DateTimeOffset now, CancellationToken cancellationToken);

    Task<SignupDoorLine> DoorLineAsync(Guid tenant, Guid linkId, CancellationToken cancellationToken);

    /// <summary>The logins that start so, of the people of the company and of who waits for it.</summary>
    Task<ISet<string>> LoginsTakenAsync(Guid tenant, string prefix, CancellationToken cancellationToken);

    Task<SignupLinkMisses> MissesAsync(Guid linkId, CancellationToken cancellationToken);

    /// <summary>Whether the people the company bought have room for one more.</summary>
    Task<bool> HasSeatAsync(Guid tenant, CancellationToken cancellationToken);

    /// <summary>Adds the account to what will be saved, as a participant and nothing else; its id.</summary>
    Task<Guid> AddAccountAsync(NewSignupAccount account, CancellationToken cancellationToken);

    /// <summary>Takes the line of the HR list for the account, if nobody took it first; when somebody did, the account is not saved.</summary>
    Task<bool> ClaimAsync(Guid rosterLineId, Guid accountId, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>Saves the request with what was added; not when its receipt or its login were taken at the same moment.</summary>
    Task<SignupSaveOutcome> SaveAsync(SignupRequestRecord request, CancellationToken cancellationToken);
}
