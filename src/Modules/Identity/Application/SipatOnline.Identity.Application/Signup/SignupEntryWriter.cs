using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Signup;

/// <summary>
/// Saves the person, in the company or in the line to be let in. One transaction: the place in the link, the line of the
/// HR list and the account go together.
/// </summary>
public sealed class SignupEntryWriter(
    IApplicationUnitOfWork unitOfWork,
    ISignupEntryStore store,
    SignupLinkFinder finder,
    SignupFreeLogins freeLogins,
    IAuditTrail audit,
    TimeProvider clock)
{
    private const string Actor = "signup";

    public async Task<Result<SignupEntry>> SaveAsync(SignupLinkState link, SignupCandidate candidate, string passwordHash, string receipt,
        CancellationToken cancellationToken)
    {
        var tenant = link.TenantId;
        var (person, known) = (candidate.Person, candidate.Known);
        var now = clock.GetUtcNow();
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);

        // takes a place, if the link is still this one, open and with room; who comes at the same moment waits here
        if (!await store.TakePlaceAsync(link.Id, link.KeyHash, candidate.Missed, now, cancellationToken))
            return Result<SignupEntry>.Failure(await finder.WhyClosedAsync(link, cancellationToken));
        // the line of the door has an end: past it, nobody else asks by it until someone of the company looks at who is there
        if (link.AtLogin && await store.DoorLineAsync(tenant, link.Id, cancellationToken) is var line && line.Waiting >= SignupDoor.WaitingLimit(line.MaxPeople))
            return Result<SignupEntry>.Failure(SignupErrors.DoorFull);

        var login = candidate.Login ?? await freeLogins.ForAsync(tenant, person.Name, cancellationToken);

        // only where the company turned it on: on the list, by a link nobody has been guessing with, with a place in what the
        // company bought, and the line still free: in. Otherwise it waits with the others, for a person to look. By the
        // login page it always waits. A direct link, or the login page made direct, lets in whoever signs up, on the list or not
        var enters = (link.Gate == SignupGate.Direct || (known is not null && !link.AtLogin && link.Instant
            && !(await store.MissesAsync(link.Id, cancellationToken)).Guarded)) && await store.HasSeatAsync(tenant, cancellationToken);
        NewSignupAccount? account = null;
        if (enters)
        {
            var made = Account(new TenantId(tenant), candidate, login, passwordHash, now);
            if (!made.IsSuccess) return made.Error;
            // somebody else may take the line of the list first: then who came later waits with the others
            if (known is null || await store.ClaimAsync(known.Id, made.Value.Person.Account.Id.Value, now, cancellationToken)) account = made.Value;
        }

        enters = account is not null;
        var userId = account?.Person.Account.Id.Value;
        var request = new SignupRequestRecord(Guid.NewGuid(), tenant, link.Id, link.Name, enters ? SignupStatus.Approved : SignupStatus.Pending, receipt,
            now, enters ? now : null, userId, enters ? null : Waiting(person, login, candidate.Login is null, passwordHash));
        await audit.WriteAsync(new AuditRecord(Actor, new TenantId(tenant),
            !enters ? SignupAuditActions.Received : known is null ? SignupAuditActions.EnteredByLink : SignupAuditActions.EnteredByList,
            "signup_request", request.Id.ToString("D"), now), cancellationToken);
        var outcome = await store.SaveAsync(request, account, cancellationToken);
        if (outcome != SignupSaveOutcome.Saved) return Result<SignupEntry>.Success(new SignupEntry(outcome, null));
        await transaction.CommitAsync(cancellationToken);
        return Result<SignupEntry>.Success(new SignupEntry(SignupSaveOutcome.Saved, userId));
    }

    /// <summary>The account of who is let in. The HR list speaks for who is on it: its name counts, and its place when it has one.</summary>
    private static Result<NewSignupAccount> Account(
        TenantId tenant, SignupCandidate candidate, LoginIdentifier login, string passwordHash, DateTimeOffset now)
    {
        var (person, known) = (candidate.Person, candidate.Known);
        var (unit, sector) = known?.UnitId is { } listed ? (listed, known.SectorId) : (person.UnitId, known?.SectorId ?? person.SectorId);
        return User.Create(tenant, login.Value, known?.Name ?? person.Name, now).Map(account => new NewSignupAccount(
            new NewParticipant(account, person.Registration, person.Email, person.Phone, unit, sector), passwordHash, person.Picture));
    }

    private static SignupWaitingData Waiting(SignupPerson person, LoginIdentifier login, bool generated, string passwordHash) =>
        new(person.Name, ProfileText.CatalogKey(person.Name), person.Registration, person.Email, person.Phone, person.UnitId, person.SectorId,
            login.Value, login.NormalizedValue, generated, passwordHash, person.Picture, person.Picture is { } picture ? SignupPicture.Version(picture) : null);
}
