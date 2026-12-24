using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Domain.Profile;
using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Signup;

/// <summary>
/// Saves the person, in the company or in the line to be let in. One transaction: the place in the link, the line of the
/// HR list, the account and the trainings already live go together.
/// </summary>
public sealed class SignupEntryWriter(
    AuditedChange audited,
    ISignupEntryStore store,
    SignupLinkFinder finder,
    SignupFreeLogins freeLogins,
    IParticipantArrival arrival,
    TimeProvider clock)
{
    /// <summary>Who signs up is nobody yet: the history says it was the signup.</summary>
    private const string Actor = "signup";

    public async Task<Result<Done>> SaveAsync(SignupLinkState link, SignupCandidate candidate, string passwordHash, string receipt,
        CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var saved = await audited.RunAsync(
            token => WriteAsync(link, candidate, passwordHash, receipt, now, token),
            entry => new AuditRecord(Actor, link.TenantId, entry.Action, SignupLines.Request, entry.RequestId.ToString("D"), now),
            cancellationToken);
        return saved.AsDone();
    }

    private async Task<Result<Entry>> WriteAsync(SignupLinkState link, SignupCandidate candidate, string passwordHash, string receipt, DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        if (await NoPlaceAsync(link, candidate, now, cancellationToken) is { } refusal) return refusal;

        var tenant = link.TenantId;
        var login = candidate.Login ?? await freeLogins.ForAsync(tenant, candidate.Person.Name, [], cancellationToken);
        NewSignupAccount? account = null;
        if (await EntersAsync(link, candidate, cancellationToken))
        {
            var made = Account(tenant, candidate, login, passwordHash, now);
            if (!made.IsSuccess) return made.Error;
            // somebody else may take the line of the list first: then who came later waits with the others
            if (candidate.Known is not { } listed || await store.ClaimAsync(listed.Id, made.Value.Person.Account.Id.Value, now, cancellationToken))
                account = made.Value;
        }

        var request = account is null
            ? SignupRequestRecord.Waits(link, receipt, now, Waiting(candidate, login, passwordHash))
            : SignupRequestRecord.Enters(link, receipt, now, account.Person.Account.Id);
        var saved = await store.SaveAsync(request, account, cancellationToken);
        if (!saved.IsSuccess) return saved.Error;
        if (account is null) return Result<Entry>.Success(new Entry(request.Id, SignupAuditActions.Received));

        // someone who arrives while a training is live starts with its days already there
        await arrival.ArrivedAsync(tenant, [account.Person.Account.Id], cancellationToken);
        return Result<Entry>.Success(new Entry(request.Id, candidate.Known is null ? SignupAuditActions.EnteredByLink : SignupAuditActions.EnteredByList));
    }

    /// <summary>Takes a place in the link, or says why there is none.</summary>
    private async Task<DomainError?> NoPlaceAsync(
        SignupLinkState link, SignupCandidate candidate, DateTimeOffset now, CancellationToken cancellationToken)
    {
        // if the link is still this one, open and with room; who comes at the same moment waits here
        if (!await store.TakePlaceAsync(link.Id, link.KeyHash, candidate.Missed, now, cancellationToken))
            return await finder.WhyClosedAsync(link, cancellationToken);
        if (!link.AtLogin) return null;
        // the line of the door has an end: past it, nobody else asks by it until someone of the company looks at who is there
        var line = await store.DoorLineAsync(link.TenantId, link.Id, cancellationToken);
        return line.Waiting >= SignupDoor.WaitingLimit(line.MaxPeople) ? SignupErrors.DoorFull : null;
    }

    /// <summary>
    /// Only where the company turned it on: on the list, by a link nobody has been guessing with, with a place in what the
    /// company bought: in. Otherwise the person waits with the others, for someone to look. By the login page they always
    /// wait. A direct link, or the login page made direct, lets in whoever signs up, on the list or not.
    /// </summary>
    private async Task<bool> EntersAsync(SignupLinkState link, SignupCandidate candidate, CancellationToken cancellationToken) =>
        (link.Gate == SignupGate.Direct || (candidate.Known is not null && !link.AtLogin && link.Instant
            && !(await store.MissesAsync(link.Id, cancellationToken)).Guarded)) && await store.HasSeatAsync(link.TenantId, cancellationToken);

    /// <summary>The account of who is let in. The HR list speaks for who is on it: its name counts, and its place when it has one.</summary>
    private static Result<NewSignupAccount> Account(
        TenantId tenant, SignupCandidate candidate, LoginIdentifier login, string passwordHash, DateTimeOffset now)
    {
        var (person, known) = (candidate.Person, candidate.Known);
        var (unit, sector) = known?.UnitId is { } listed ? (listed, known.SectorId) : (person.UnitId, known?.SectorId ?? person.SectorId);
        return User.Create(tenant, login.Value, known?.Name ?? person.Name, now).Map(account => new NewSignupAccount(
            new NewParticipant(account, person.Registration, person.Email, person.Phone, unit, sector), passwordHash, person.Picture));
    }

    private static SignupWaitingData Waiting(SignupCandidate candidate, LoginIdentifier login, string passwordHash)
    {
        var person = candidate.Person;
        return new(person.Name, ProfileText.CatalogKey(person.Name), person.Registration, person.Email, person.Phone, person.UnitId, person.SectorId,
            login.Value, login.NormalizedValue, candidate.Login is null, passwordHash, person.Picture,
            person.Picture is { } picture ? PictureVersion.Of(picture) : null);
    }

    /// <summary>The request saved, and what the history says of it.</summary>
    private sealed record Entry(Guid RequestId, string Action);
}
