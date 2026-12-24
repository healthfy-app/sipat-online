using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Identity.Domain.Signup.Links;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Signup;

/// <summary>
/// Someone of the company, or someone waiting, already has this registration. Who is on the list is not held by someone
/// waiting with their number: that one is not them, and the company sees it with the reason.
/// </summary>
public sealed class SignupPersonCheck(ISignupDirectory directory)
{
    public async Task<DomainError?> RefusalAsync(SignupLinkRecord link, SignupPerson person, bool onTheList, CancellationToken cancellationToken)
    {
        if (person.Registration is not { } number || LoginIdentifier.Create(number) is not { IsSuccess: true } login) return null;
        var owners = await directory.OwnerNamesAsync(link.TenantId, login.Value.NormalizedValue, number, cancellationToken);
        // the login page is in front of anyone: there, only who says the name of a login is told that it exists. Whoever tries
        // one number after the other learns of no login, waits with the others, and the company sees that it has an owner
        if (owners.Count > 0 && (!link.AtLogin || owners.Any(owner => SignupName.IsSame(person.Name, owner)))) return SignupErrors.PersonExists;
        // what the number alone does tell, whatever the name: that someone already asked to come in with it. It stays, for whoever
        // asks twice to know that the first one arrived, and each of these answers counts in the refusals of the minute
        return !onTheList && await directory.IsWaitingAsync(link.TenantId, login.Value.NormalizedValue, number, cancellationToken) ? SignupErrors.Waiting : null;
    }
}
