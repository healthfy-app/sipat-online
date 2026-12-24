using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Domain.Import;

/// <summary>
/// What a sheet keeps while its lines are read, so a line sees what the lines before it took: the logins, the first line
/// of each person and who has each registration.
/// </summary>
public sealed class ImportSheet
{
    private ImportSheet(DateTimeOffset now, bool createOnly, HashSet<string> takenLogins, Dictionary<string, RegistrationOwner> registrations)
    {
        Now = now;
        CreateOnly = createOnly;
        TakenLogins = takenLogins;
        Registrations = registrations;
    }

    /// <summary>When the sheet is read: the moment the people it creates were created.</summary>
    public DateTimeOffset Now { get; }

    /// <summary>The form of one person: a line that names someone who already exists is refused instead of updating them.</summary>
    public bool CreateOnly { get; }

    /// <summary>The logins, as logins are compared, that a generated one may not take.</summary>
    public ISet<string> TakenLogins { get; }

    /// <summary>The first line accepted for each person of the sheet, by what makes the line theirs.</summary>
    public IDictionary<string, int> FirstRowOf { get; } = new Dictionary<string, int>(StringComparer.Ordinal);

    /// <summary>Who has each registration, with what the lines before changed and created.</summary>
    public IDictionary<string, RegistrationOwner> Registrations { get; }

    /// <summary>
    /// The logins the sheet names explicitly are kept out of the generated ones from the start, so a generated login never
    /// takes a later line's.
    /// </summary>
    public static ImportSheet Start(IReadOnlyList<ImportRow> rows, ImportCompany company, bool createOnly, DateTimeOffset now)
    {
        var takenLogins = company.People.Keys.ToHashSet(StringComparer.Ordinal);
        foreach (var row in rows)
        {
            var registration = ProfileText.RegistrationNumber(row.RegistrationNumber) is { IsSuccess: true } typed ? typed.Value.Value : null;
            if (SheetText.Lookup(row.Login, registration) is { } explicitLogin && LoginIdentifier.Create(explicitLogin) is { IsSuccess: true } login)
                takenLogins.Add(login.Value.NormalizedValue);
        }

        return new ImportSheet(now, createOnly, takenLogins, new Dictionary<string, RegistrationOwner>(company.Registrations, StringComparer.Ordinal));
    }

    /// <summary>Gives a registration to someone of the company; the one they had is free again for a later line.</summary>
    public void Renumber(ImportPerson person, string registration, int row)
    {
        if (person.RegistrationNumber is { } previous && Registrations.TryGetValue(previous, out var holder) && holder.Person?.Id == person.Id)
            Registrations.Remove(previous);
        Registrations[registration] = new RegistrationOwner(person, row);
    }
}
