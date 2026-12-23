using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>Lets the people found in, one by one, inside the transaction of the decision: who cannot be stays waiting, with the reason.</summary>
public sealed class SignupApproval(ISignupDecisionStore store, SignupFreeLogins freeLogins, SignupDeskHistory history, TimeProvider clock)
{
    public async Task<(List<Guid> Entered, List<SignupLeftOut> Left)> AdmitAsync(Guid tenant, IReadOnlyList<SignupDeskRequest> waiting, Guid? decidedBy, bool withoutPicture,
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
                ? await freeLogins.ForAsync(tenant, request.Name, cancellationToken) : LoginIdentifier.Create(request.Login).Value;
            var picture = withoutPicture ? null : request.Picture;
            var account = await store.AdmitAsync(new NewSignupAccount(tenant, login, request.Name, request.PasswordHash!, now, request.Registration, request.Email,
                request.Phone, request.UnitId, request.SectorId, picture), picture is null ? null : request.PictureVersion ?? SignupPicture.Version(picture), cancellationToken);
            taken.Logins.Add(login.NormalizedValue);
            if (request.Registration is { } registration) taken.Registrations.Add(registration);
            store.Decide(request.Id, SignupStatus.Approved, account, decidedBy, now);
            await history.RequestAsync("signup.request.approved", request.Id, cancellationToken);
            entered.Add(account);
        }

        return (entered, left);
    }
}
