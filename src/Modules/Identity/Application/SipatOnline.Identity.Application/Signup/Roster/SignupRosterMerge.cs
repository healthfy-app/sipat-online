using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Signup.Roster;

/// <summary>
/// Adds a sheet to the list: a registration that is there is updated, a new one is added, nobody is taken out. A unit or
/// a sector the company does not have refuses its line: the list does not invent places.
/// </summary>
public sealed class SignupRosterMerge
{
    private readonly SignupRosterBook book;
    private readonly HashSet<string> seen = new(StringComparer.Ordinal);
    private readonly List<SignupRosterRefusal> refused = [];
    private readonly List<SignupRosterEntry> changed = [];
    private readonly List<SignupRosterEntry> added = [];
    private int unchanged;

    private SignupRosterMerge(SignupRosterBook book) => this.book = book;

    public static Result<SignupRosterChanges> Merge(SignupRosterBook book, IReadOnlyList<SignupRosterRow> rows)
    {
        var merge = new SignupRosterMerge(book);
        foreach (var row in rows)
        {
            if (merge.Read(row) is not { } line) continue;
            if (book.Lines.TryGetValue(line.Registration, out var kept)) merge.Update(kept, line);
            else if (merge.IsFull) return SignupRosterErrors.Full;
            else merge.added.Add(line with { UserId = merge.OwnerOf(line.Registration) });
        }

        return Result<SignupRosterChanges>.Success(merge.Changes());
    }

    private bool IsFull => book.Lines.Count + added.Count >= SignupRosterErrors.MaximumLines;

    /// <summary>The line of the sheet as a new one of the list, or null, with the reason kept, when it cannot be in it.</summary>
    private SignupRosterEntry? Read(SignupRosterRow row)
    {
        if (ProfileText.RegistrationNumber(row.Registration) is not { IsSuccess: true, Value.Value: { } number })
            return Refused(row, ProfileText.IsScientificNotation(row.Registration) ? UserErrors.ScientificNotation : SignupRosterErrors.RegistrationMissing);
        if (SignupName.Clean(row.Name) is not { } name) return Refused(row, SignupRosterErrors.NameMissing);
        if (!seen.Add(number)) return Refused(row, SignupRosterErrors.Repeated(number));
        if (!TryPlace(book.Units, row.Unit, out var unitId)) return Refused(row, SignupRosterErrors.UnitUnknown(row.Unit!));
        if (!TryPlace(book.Sectors, row.Sector, out var sectorId)) return Refused(row, SignupRosterErrors.SectorUnknown(row.Sector!));
        return new SignupRosterEntry(Guid.NewGuid(), number, name, unitId, sectorId, null, null);
    }

    private SignupRosterEntry? Refused(SignupRosterRow row, string why)
    {
        refused.Add(new SignupRosterRefusal(row.Row, why));
        return null;
    }

    private void Update(SignupRosterEntry kept, SignupRosterEntry line)
    {
        // a blank cell never erases what is there
        var next = kept with { Name = line.Name, UnitId = line.UnitId ?? kept.UnitId, SectorId = line.SectorId ?? kept.SectorId };
        if (next != kept) changed.Add(next);
        else unchanged++;
    }

    /// <summary>Who of the company already has this registration, or the login it makes.</summary>
    private Guid? OwnerOf(string registration)
    {
        if (book.ByRegistration.TryGetValue(registration, out var registered)) return registered;
        return book.ByLogin.TryGetValue(LoginIdentifier.Create(registration).Value.NormalizedValue, out var account) ? account : null;
    }

    private SignupRosterChanges Changes()
    {
        var alreadyIn = added.Count(line => line.UserId is not null);
        return new SignupRosterChanges(new SignupRosterResult(added.Count - alreadyIn, changed.Count, unchanged, alreadyIn, refused), changed, added);
    }

    private static bool TryPlace(IReadOnlyDictionary<string, Guid> places, string? name, out Guid? id)
    {
        id = null;
        if (string.IsNullOrWhiteSpace(name)) return true;
        if (!places.TryGetValue(ProfileText.CatalogKey(name), out var found)) return false;
        id = found;
        return true;
    }
}
