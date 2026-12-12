using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Signup.Roster;

/// <summary>
/// Adds a sheet to the list: a registration that is there is updated, a new one is added, nobody is taken out. A unit or
/// a sector the company does not have refuses its line: the list does not invent places.
/// </summary>
public static class SignupRosterMerge
{
    public static Result<SignupRosterChanges> Merge(SignupRosterBook book, IReadOnlyList<SignupRosterRow> rows)
    {
        int added = 0, updated = 0, unchanged = 0, alreadyIn = 0;
        var refused = new List<SignupRosterRefusal>();
        var changed = new List<SignupRosterEntry>();
        var adding = new List<SignupRosterEntry>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var count = book.Lines.Count;
        foreach (var row in rows)
        {
            if (ProfileText.RegistrationNumber(row.Registration) is not { IsSuccess: true, Value.Value: { } number })
            {
                refused.Add(new SignupRosterRefusal(row.Row, ProfileText.IsScientificNotation(row.Registration) ? ProfileText.ScientificNotationMessage : "Falta a matrícula, ou ela não é válida."));
                continue;
            }

            if (SignupName.Clean(row.Name) is not { } name)
            {
                refused.Add(new SignupRosterRefusal(row.Row, "Falta o nome completo, ou ele tem caracteres que não são letras."));
                continue;
            }

            if (!seen.Add(number))
            {
                refused.Add(new SignupRosterRefusal(row.Row, $"Matrícula repetida na planilha: {number}."));
                continue;
            }

            if (!TryPlace(book.Units, row.Unit, out var unitId))
            {
                refused.Add(new SignupRosterRefusal(row.Row, $"A unidade “{row.Unit!.Trim()}” não está cadastrada na empresa."));
                continue;
            }

            if (!TryPlace(book.Sectors, row.Sector, out var sectorId))
            {
                refused.Add(new SignupRosterRefusal(row.Row, $"O setor “{row.Sector!.Trim()}” não está cadastrado na empresa."));
                continue;
            }

            if (book.Lines.TryGetValue(number, out var line))
            {
                // a blank cell never erases what is there
                var next = line with { Name = name, UnitId = unitId ?? line.UnitId, SectorId = sectorId ?? line.SectorId };
                if (next != line)
                {
                    changed.Add(next);
                    updated++;
                }
                else unchanged++;
                continue;
            }

            if (count + 1 > SignupRosterErrors.MaximumLines) return Result<SignupRosterChanges>.Failure(SignupRosterErrors.Full);
            var owner = book.ByRegistration.TryGetValue(number, out var registered) ? registered
                : book.ByLogin.TryGetValue(LoginIdentifier.Create(number).Value.NormalizedValue, out var account) ? account : (Guid?)null;
            adding.Add(new SignupRosterEntry(Guid.NewGuid(), number, name, unitId, sectorId, owner, null));
            count++;
            if (owner is null) added++;
            else alreadyIn++;
        }

        return Result<SignupRosterChanges>.Success(new SignupRosterChanges(new SignupRosterResult(added, updated, unchanged, alreadyIn, refused), changed, adding));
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
