using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>What the company already knows, that who waits is checked against: its people and its HR list.</summary>
public interface ISignupChecks
{
    Task<IReadOnlyList<SignupKnownPerson>> KnownPeopleAsync(TenantId tenant, CancellationToken cancellationToken);

    /// <summary>Which of these logins and registrations already belong to someone of the company.</summary>
    Task<SignupTaken> TakenAsync(TenantId tenant, IReadOnlyCollection<string> logins, IReadOnlyCollection<string> registrations, CancellationToken cancellationToken);

    /// <summary>The lines of the HR list with these registrations.</summary>
    Task<IReadOnlyDictionary<string, SignupRosterMatch>> RosterLinesAsync(TenantId tenant, IReadOnlyCollection<string> registrations, CancellationToken cancellationToken);
}
