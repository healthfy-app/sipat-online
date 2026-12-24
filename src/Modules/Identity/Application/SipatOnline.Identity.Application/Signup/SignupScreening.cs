using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Signup;

/// <summary>
/// Whether the form gets someone a request: who it says it is, against the people of the company, who waits and the HR
/// list. Every refusal that tells who exists is counted for the address.
/// </summary>
public sealed class SignupScreening(
    SignupFormReader reader,
    ISignupDirectory directory,
    SignupPersonCheck people,
    ISignupLinks links,
    SignupRefusalCounter refusals)
{
    public async Task<Result<SignupCandidate>> ScreenAsync(RegisterSignupCommand form, SignupLinkState link, CancellationToken cancellationToken)
    {
        var read = await reader.ReadAsync(form, link, cancellationToken);
        if (!read.IsSuccess) return read.Error;
        var person = read.Value;
        var tenant = link.TenantId;

        // the HR list speaks for who is on it: the name, the unit and the sector it has are the ones that count
        var line = person.Registration is { } number ? await directory.RosterLineAsync(tenant, number, cancellationToken) : null;
        var known = line is not null && line.UserId is null && SignupName.IsSame(person.Name, line.Name) ? line : null;

        if (await people.RefusalAsync(link, person, known is not null, cancellationToken) is { } refusal)
            return await refusals.CountedAsync(tenant, form.Address, refusal, cancellationToken);
        // a name and a registration that are not together on the list: a slip of the finger, or someone trying one after the other
        var missed = known is null && (line is not null || await directory.HasRosterAsync(tenant, cancellationToken));
        if (known is null && link.Gate == SignupGate.RosterOnly)
        {
            await links.CountMissAsync(link.Id, cancellationToken);
            return await refusals.CountedAsync(tenant, form.Address, SignupErrors.NotOnRoster, cancellationToken);
        }

        return WithLogin(new SignupCandidate(person, known, missed, Login: null), form.Password);
    }

    /// <summary>What the person will sign in with: the registration, when they gave one that can be a login, and a password that is not it.</summary>
    private static Result<SignupCandidate> WithLogin(SignupCandidate candidate, string? password)
    {
        var person = candidate.Person;
        var login = person.Registration is { } registration ? LoginIdentifier.Create(registration) : null;
        if (login is { IsSuccess: false }) return SignupErrors.LoginInvalid;
        if (SignupPassword.Refusal(password, login?.Value.Value ?? ProfileText.LoginCandidate(person.Name)) is { } weak) return weak;
        return Result<SignupCandidate>.Success(candidate with { Login = login?.Value });
    }
}
