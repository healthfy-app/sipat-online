using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>Checks who waits against the people of the company and its HR list.</summary>
/// <remarks>To a coordinator an alert tells about nobody outside their units: not who has the name, nor the name the HR list has.</remarks>
public sealed class SignupAlerts(ISignupQueueQueries queue)
{
    public async Task<IReadOnlyDictionary<Guid, SignupAlert>> ReadAsync(TenantId tenant, CompanyReach reach, bool hasList, IReadOnlyCollection<SignupAsking> people,
        CancellationToken cancellationToken)
    {
        if (people.Count == 0) return new Dictionary<Guid, SignupAlert>();
        var users = await queue.KnownPeopleAsync(tenant, cancellationToken);
        var registrations = people.Select(item => item.Registration).OfType<string>().ToArray();
        var lines = hasList ? await queue.RosterLinesAsync(tenant, registrations, cancellationToken) : new Dictionary<string, SignupRosterMatch>();
        return For(reach, hasList, people, users, lines);
    }

    public static IReadOnlyDictionary<Guid, SignupAlert> For(CompanyReach reach, bool hasList, IReadOnlyCollection<SignupAsking> people,
        IReadOnlyCollection<SignupKnownPerson> users, IReadOnlyDictionary<string, SignupRosterMatch> lines)
    {
        var participants = users.Where(user => reach.Covers(user.UnitId)).Select(user => ProfileText.CatalogKey(user.DisplayName)).ToHashSet(StringComparer.Ordinal);
        var logins = users.Select(user => user.NormalizedLogin).ToHashSet(StringComparer.Ordinal);
        var taken = users.Select(user => user.Registration).OfType<string>().ToHashSet(StringComparer.Ordinal);
        var known = new Dictionary<Guid, SignupAlert>();
        foreach (var (id, name, nameKey, registration, login) in people)
        {
            var alerts = new List<string>();
            var line = registration is null ? null : lines.GetValueOrDefault(registration);
            // a line that was used says it all: whoever used it has the login
            var used = line is { UserId: not null };
            if (!used && ((login is not null && logins.Contains(login)) || (registration is not null && taken.Contains(registration)))) alerts.Add("taken");
            if (hasList && line is null) alerts.Add("off_list");
            else if (used) alerts.Add("claimed");
            else if (line is not null && !SignupName.IsSame(name, line.Name)) alerts.Add("other_name");
            if (participants.Contains(nameKey)) alerts.Add("same_name");
            known[id] = new SignupAlert(alerts, reach.WholeCompany && line is not null && !SignupName.IsSame(name, line.Name) ? line.Name : null);
        }

        return known;
    }
}
