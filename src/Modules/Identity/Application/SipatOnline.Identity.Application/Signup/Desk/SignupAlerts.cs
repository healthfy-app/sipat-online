using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>Checks who waits against the people of the company and its HR list.</summary>
/// <remarks>To a coordinator an alert tells about nobody outside their units: not who has the name, nor the name the HR list has.</remarks>
public sealed class SignupAlerts(ISignupChecks checks)
{
    /// <summary>The names, as names are compared, of the people within reach.</summary>
    public async Task<IReadOnlySet<string>> NamesAsync(TenantId tenant, CompanyReach reach, CancellationToken cancellationToken) =>
        (await checks.PeopleNamesAsync(tenant, reach.Narrow(PeopleScope.Everyone), cancellationToken)).Select(ProfileText.CatalogKey).ToHashSet(StringComparer.Ordinal);

    /// <summary>What does not match about each of these people: only what they typed is asked of the company.</summary>
    /// <param name="names">What <see cref="NamesAsync"/> gave.</param>
    /// <param name="hasList">Whether the company has an HR list: without one nobody is off it.</param>
    public async Task<IReadOnlyDictionary<Guid, SignupAlert>> ReadAsync(
        TenantId tenant, CompanyReach reach, IReadOnlySet<string> names, bool hasList, IReadOnlyCollection<SignupAsking> people, CancellationToken cancellationToken)
    {
        if (people.Count == 0) return new Dictionary<Guid, SignupAlert>();
        var registrations = people.Select(item => item.Registration).OfType<string>().ToArray();
        var taken = await checks.TakenAsync(tenant, people.Select(item => item.Login).OfType<string>().ToArray(), registrations, cancellationToken);
        var lines = hasList ? await checks.RosterLinesAsync(tenant, registrations, cancellationToken) : new Dictionary<string, SignupRosterMatch>();
        return people.ToDictionary(item => item.Id, Alert);

        SignupAlert Alert(SignupAsking person)
        {
            var line = person.Registration is null ? null : lines.GetValueOrDefault(person.Registration);
            // a line that was used says it all: whoever used it has the login
            var used = line is { UserId: not null };
            var renamed = line is not null && !SignupName.IsSame(person.Name, line.Name);
            var alerts = new List<string>();
            if (!used && (Has(taken.Logins, person.Login) || Has(taken.Registrations, person.Registration))) alerts.Add("taken");
            if (hasList && line is null) alerts.Add("off_list");
            else if (used) alerts.Add("claimed");
            else if (renamed) alerts.Add("other_name");
            if (names.Contains(person.NameKey)) alerts.Add("same_name");
            return new SignupAlert(alerts, reach.WholeCompany && renamed ? line!.Name : null);
        }

        static bool Has(ISet<string> taken, string? value) => value is not null && taken.Contains(value);
    }

    /// <summary>Of who waits, in the order they came, the ones with nothing to say about: on the HR list as they said. Nobody without a list.</summary>
    /// <param name="names">What <see cref="NamesAsync"/> gave.</param>
    public async Task<IReadOnlyList<Guid>> CleanAsync(TenantId tenant, IReadOnlySet<string> names, SignupSearch search, CancellationToken cancellationToken) =>
        (await checks.ListedAsync(tenant, search, cancellationToken))
            .Where(item => SignupName.IsSame(item.Name, item.ListName) && !names.Contains(item.NameKey))
            .Select(item => item.Id).ToArray();
}
