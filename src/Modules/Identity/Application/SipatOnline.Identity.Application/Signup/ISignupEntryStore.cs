using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Signup;

namespace SipatOnline.Identity.Application.Signup;

/// <summary>
/// The saving of a request, step by step inside one transaction: the place taken in the link holds its row, so who signs
/// up by the same link at the same moment waits, and the login drawn from a name is never disputed by them.
/// </summary>
public interface ISignupEntryStore
{
    /// <summary>Takes a place, if the link still has this key, is open, in time and with room; counts a miss of the HR list with it.</summary>
    Task<bool> TakePlaceAsync(Guid linkId, string keyHash, bool missed, DateTimeOffset now, CancellationToken cancellationToken);

    Task<SignupDoorLine> DoorLineAsync(TenantId tenant, Guid linkId, CancellationToken cancellationToken);

    /// <summary>The logins that start so, of the people of the company and of who waits for it.</summary>
    Task<ISet<string>> LoginsTakenAsync(TenantId tenant, string prefix, CancellationToken cancellationToken);

    Task<SignupLinkMisses> MissesAsync(Guid linkId, CancellationToken cancellationToken);

    /// <summary>Whether the people the company bought have room for one more.</summary>
    Task<bool> HasSeatAsync(TenantId tenant, CancellationToken cancellationToken);

    /// <summary>Takes the line of the HR list for an account about to be made, if nobody took it first.</summary>
    Task<bool> ClaimAsync(Guid rosterLineId, Guid accountId, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>
    /// Saves the request and, of who is let in, the account, as a participant and nothing else. Neither is saved when the
    /// receipt (<see cref="SignupErrors.ReceiptTaken"/>) or the login (<see cref="SignupErrors.LoginTaken"/>) were taken at
    /// the same moment.
    /// </summary>
    Task<Result<Done>> SaveAsync(SignupRequestRecord request, NewSignupAccount? account, CancellationToken cancellationToken);
}
