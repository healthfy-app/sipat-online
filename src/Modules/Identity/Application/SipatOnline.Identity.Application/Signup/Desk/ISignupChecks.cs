using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Signup.Desk;
using SipatOnline.Identity.Domain.Signup.Roster;

namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>What the company already knows, that who waits is checked against: its people and its HR list.</summary>
public interface ISignupChecks
{
    /// <summary>Which of these logins and registrations already belong to someone of the company.</summary>
    Task<SignupTaken> TakenAsync(TenantId tenant, IReadOnlyCollection<string> logins, IReadOnlyCollection<string> registrations, CancellationToken cancellationToken);

    /// <summary>The lines of the HR list with these registrations, without the places the company put away since.</summary>
    Task<IReadOnlyDictionary<string, ListedPerson>> RosterLinesAsync(TenantId tenant, IReadOnlyCollection<string> registrations, CancellationToken cancellationToken);

    /// <summary>The names of the company's people of the scope.</summary>
    Task<IReadOnlyList<string>> PeopleNamesAsync(TenantId tenant, PeopleScope scope, CancellationToken cancellationToken);

    /// <summary>
    /// Of who waits, in the order they came, the ones on a line of the HR list nobody used yet, with a login and a
    /// registration that are nobody's: only the names are left to compare.
    /// </summary>
    Task<IReadOnlyList<SignupListed>> ListedAsync(TenantId tenant, SignupSearch search, CancellationToken cancellationToken);
}
