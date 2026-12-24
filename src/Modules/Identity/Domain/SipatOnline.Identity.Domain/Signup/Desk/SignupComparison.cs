using SipatOnline.Identity.Domain.Signup.Roster;

namespace SipatOnline.Identity.Domain.Signup.Desk;

/// <summary>What the company knows, against what each person who waits typed.</summary>
/// <param name="lines">The lines of the HR list with the registrations typed; null when the company has no list, and then nobody is off it.</param>
/// <param name="names">The names, as names are compared, of the people within reach.</param>
/// <param name="tellsNames">Whether the name the list has may be told: only to who reaches the whole company.</param>
public sealed class SignupComparison(
    SignupTaken taken, IReadOnlyDictionary<string, ListedPerson>? lines, IReadOnlySet<string> names, bool tellsNames)
{
    public SignupAlert Of(SignupAsking person)
    {
        var line = person.Registration is null ? null : lines?.GetValueOrDefault(person.Registration);
        // a line that was used says it all: whoever used it has the login
        var used = line is { UserId: not null };
        var renamed = line is not null && !SignupName.IsSame(person.Name, line.Name);
        var alerts = new List<string>();
        if (!used && IsTaken(person)) alerts.Add("taken");
        if (lines is not null && line is null) alerts.Add("off_list");
        else if (used) alerts.Add("claimed");
        else if (renamed) alerts.Add("other_name");
        if (names.Contains(person.NameKey)) alerts.Add("same_name");
        return new SignupAlert(alerts, tellsNames && renamed ? line!.Name : null);
    }

    private bool IsTaken(SignupAsking person) =>
        (person.Login is { } login && taken.Logins.Contains(login))
        || (person.Registration is { } registration && taken.Registrations.Contains(registration));
}
