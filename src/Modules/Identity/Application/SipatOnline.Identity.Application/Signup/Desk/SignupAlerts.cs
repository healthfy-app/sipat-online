using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Identity.Domain.Signup.Desk;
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
        var lines = hasList ? await checks.RosterLinesAsync(tenant, registrations, cancellationToken) : null;
        var company = new SignupComparison(taken, lines, names, reach.WholeCompany);
        return people.ToDictionary(item => item.Id, company.Of);
    }

    /// <summary>Of who waits, in the order they came, the ones with nothing to say about: on the HR list as they said. Nobody without a list.</summary>
    /// <param name="names">What <see cref="NamesAsync"/> gave.</param>
    public async Task<IReadOnlyList<Guid>> CleanAsync(TenantId tenant, IReadOnlySet<string> names, SignupSearch search, CancellationToken cancellationToken) =>
        (await checks.ListedAsync(tenant, search, cancellationToken))
            .Where(item => SignupName.IsSame(item.Name, item.ListName) && !names.Contains(item.NameKey))
            .Select(item => item.Id).ToArray();
}
