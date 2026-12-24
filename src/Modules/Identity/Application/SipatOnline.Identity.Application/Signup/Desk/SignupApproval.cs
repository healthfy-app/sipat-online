using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.People;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Identity.Domain.Signup.Desk;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>Lets the people found in, inside the transaction of the decision, as the HR list has them: who cannot be stays waiting, with the reason.</summary>
public sealed class SignupApproval(
    ISignupDecisionStore store,
    ISignupChecks checks,
    ISignupSeats seats,
    SignupFreeLogins freeLogins,
    IParticipantArrival arrival,
    TimeProvider clock)
{
    public async Task<Result<SignupDecided>> AdmitAsync(CompanyManager manager, IReadOnlyCollection<Guid> ids, bool withoutPicture, CancellationToken cancellationToken)
    {
        var (tenant, reach, me) = manager;
        var waiting = await store.HoldAsync(tenant, reach.Narrow(PeopleScope.Everyone), ids, cancellationToken);
        var now = clock.GetUtcNow();
        var (admitted, left) = await SortAsync(tenant, waiting, withoutPicture, now, cancellationToken);
        // who stays waiting takes no place of what the company bought
        if (await seats.RefusalAsync(tenant, admitted.Count, reach.WholeCompany, cancellationToken) is { } full) return full;
        if (admitted.Count > 0)
        {
            // someone saved the same login at the same time (the HR sheet): nothing of this stays
            if (!await store.AdmitAsync(tenant, admitted, me, now, cancellationToken)) return SignupDeskErrors.Conflict;
            // people who arrive while a training is live start with its days already there; in the same transaction, so a
            // delivery that fails leaves them waiting, to be let in again
            await arrival.ArrivedAsync(tenant, admitted.Select(item => item.Account.Person.Account.Id).ToArray(), cancellationToken);
        }

        return Result<SignupDecided>.Success(new SignupDecided(admitted.Select(item => item.RequestId).ToArray(), left));
    }

    /// <summary>Who can be let in, with the account they get, and who cannot.</summary>
    private async Task<(IReadOnlyList<SignupAdmission> Admitted, IReadOnlyList<SignupLeftOut> Left)> SortAsync(
        TenantId tenant, IReadOnlyList<SignupDeskRequest> waiting, bool withoutPicture, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var admitted = new List<SignupAdmission>();
        var left = new List<SignupLeftOut>();
        var registrations = waiting.Select(item => item.Registration).OfType<string>().ToArray();
        var taken = await checks.TakenAsync(tenant, waiting.Select(item => item.NormalizedLogin).ToArray(), registrations, cancellationToken);
        var lines = await checks.RosterLinesAsync(tenant, registrations, cancellationToken);
        foreach (var request in waiting)
        {
            var line = request.Registration is { } number ? lines.GetValueOrDefault(number) : null;
            var entrant = new SignupEntrant(request.Name, request.UnitId, request.SectorId).By(line?.Is(request.Name) == true ? line : null);
            var account = await AccountAsync(tenant, request, entrant.Name, taken, now, cancellationToken);
            if (!account.IsSuccess)
            {
                left.Add(new SignupLeftOut(request.Id, request.Name, account.Error.Message));
                continue;
            }

            var person = new NewParticipant(account.Value, request.Registration, request.Email, request.Phone, entrant.UnitId, entrant.SectorId);
            admitted.Add(new SignupAdmission(request.Id, new NewSignupAccount(person, request.PasswordHash!, withoutPicture ? null : request.Picture)));
            taken.Logins.Add(account.Value.LoginIdentifier.NormalizedValue);
            if (request.Registration is { } registration) taken.Registrations.Add(registration);
        }

        return (admitted, left);
    }

    private async Task<Result<User>> AccountAsync(
        TenantId tenant, SignupDeskRequest request, string name, SignupTaken taken, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var loginTaken = taken.Logins.Contains(request.NormalizedLogin);
        if ((request.Registration is { } number && taken.Registrations.Contains(number)) || (loginTaken && !request.LoginGenerated))
            return SignupDeskErrors.RegistrationLeftOut;
        // a login made from the name gives way to whoever took it meanwhile: the person's own screen shows the new one
        var login = loginTaken ? (await freeLogins.ForAsync(tenant, request.Name, taken.Logins, cancellationToken)).Value : request.Login;
        return User.Create(tenant, login, name, now);
    }
}
