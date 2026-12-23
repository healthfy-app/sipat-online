using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>Lets the people found in, one by one, inside the transaction of the decision: who cannot be stays waiting, with the reason.</summary>
public sealed class SignupApproval(ISignupDecisionStore store, SignupFreeLogins freeLogins, SignupDeskHistory history, TimeProvider clock)
{
    public async Task<(List<Guid> Entered, List<SignupLeftOut> Left)> AdmitAsync(TenantId tenant, IReadOnlyList<SignupDeskRequest> waiting, Guid? decidedBy, bool withoutPicture,
        CancellationToken cancellationToken)
    {
        var entered = new List<Guid>();
        var left = new List<SignupLeftOut>();
        var now = clock.GetUtcNow();
        var taken = await store.TakenAsync(tenant, waiting.Select(item => item.NormalizedLogin).ToArray(),
            waiting.Select(item => item.Registration).OfType<string>().ToArray(), cancellationToken);
        foreach (var request in waiting)
        {
            if (request.Registration is { } number && taken.Registrations.Contains(number) || (taken.Logins.Contains(request.NormalizedLogin) && !request.LoginGenerated))
            {
                left.Add(new SignupLeftOut(request.Id, request.Name, SignupDeskErrors.RegistrationLeftOut));
                continue;
            }

            // a login made from the name gives way to whoever took it meanwhile: the person's own screen shows the new one
            var login = request.LoginGenerated && taken.Logins.Contains(request.NormalizedLogin)
                ? await freeLogins.ForAsync(tenant, request.Name, taken.Logins, cancellationToken) : LoginIdentifier.Create(request.Login).Value;
            var account = User.Create(tenant, login.Value, request.Name, now);
            if (!account.IsSuccess)
            {
                left.Add(new SignupLeftOut(request.Id, request.Name, account.Error.Message));
                continue;
            }

            var person = new NewParticipant(account.Value, request.Registration, request.Email, request.Phone, request.UnitId, request.SectorId);
            await store.AdmitAsync(new NewSignupAccount(person, request.PasswordHash!, withoutPicture ? null : request.Picture), cancellationToken);
            taken.Logins.Add(login.NormalizedValue);
            if (request.Registration is { } registration) taken.Registrations.Add(registration);
            var id = account.Value.Id.Value;
            store.Decide(request.Id, SignupStatus.Approved, id, decidedBy, now);
            await history.RequestAsync("signup.request.approved", request.Id, cancellationToken);
            entered.Add(id);
        }

        return (entered, left);
    }
}
