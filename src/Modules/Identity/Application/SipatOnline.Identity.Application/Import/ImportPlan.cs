namespace SipatOnline.Identity.Application.Import;

/// <summary>What a sheet comes to, line by line, before anything of it is saved.</summary>
public sealed class ImportPlan
{
    private readonly List<ImportRejection> rejected = [];
    private readonly List<LineCreated> creates = [];
    private readonly List<ImportPerson> touched = [];
    private readonly List<ImportPerson> changed = [];
    private readonly List<PasswordChange> pendingPasswords = [];
    private readonly List<PasswordChange> newPasswords = [];

    public IReadOnlyList<ImportRejection> Rejected => rejected;

    public IReadOnlyList<LineCreated> Creates => creates;

    /// <summary>The ones who already existed and the sheet names.</summary>
    public IReadOnlyList<ImportPerson> Touched => touched;

    /// <summary>Of those, the ones whose record the sheet changes.</summary>
    public IReadOnlyList<ImportPerson> Changed => changed;

    /// <summary>The passwords the sheet brings for people who exist, before knowing whether they are already theirs.</summary>
    public IReadOnlyList<PasswordChange> PendingPasswords => pendingPasswords;

    /// <summary>The ones that are not: they become the people's passwords.</summary>
    public IReadOnlyList<PasswordChange> NewPasswords => newPasswords;

    public int Updated { get; private set; }

    public int Unchanged { get; private set; }

    public void Refuse(int row, string? login, string message) => rejected.Add(new ImportRejection(row, login, message));

    public void Create(LineCreated created) => creates.Add(created);

    public void Update(LineUpdated updated, int row)
    {
        if (updated.Changed)
        {
            Updated++;
            changed.Add(updated.Person);
        }
        else
        {
            Unchanged++;
        }

        touched.Add(updated.Person);
        if (updated.Password is { } password)
            pendingPasswords.Add(new PasswordChange(updated.Person, password, updated.Changed,
                new ImportCredential(row, updated.Person.DisplayName, updated.Person.Login)));
    }

    /// <summary>
    /// Which of the pending passwords are not already the people's, in the same order: those become theirs, and a line that
    /// changed nothing else now counts as an update.
    /// </summary>
    public void PasswordsDiffer(IReadOnlyList<bool> differs)
    {
        for (var index = 0; index < pendingPasswords.Count; index++)
        {
            if (!differs[index]) continue;
            var change = pendingPasswords[index];
            newPasswords.Add(change);
            if (change.RecordChanged) continue;
            Unchanged--;
            Updated++;
        }
    }
}
