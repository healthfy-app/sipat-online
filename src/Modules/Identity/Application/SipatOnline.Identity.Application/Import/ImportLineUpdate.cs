using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Identity.Application.Passwords;

namespace SipatOnline.Identity.Application.Import;

/// <summary>
/// What a line does to someone who exists: only what it informs changes; the login and the active flag stay as they are.
/// The password of the sheet is a collaborator's new password; an administrator's, a coordinator's and one's own are
/// changed one by one only.
/// </summary>
public sealed class ImportLineUpdate(IPasswordRules passwords)
{
    public async Task<LineOutcome> ApplyAsync(LineFacts facts, ImportPerson person, ImportCompany company, ImportSheet sheet)
    {
        var row = facts.Row;
        if (facts.Line.Registration is { } registration && sheet.Registrations.TryGetValue(registration, out var holder) && holder.Person?.Id != person.Id)
            return new LineRefused(facts.ShownLogin, ImportLineErrors.RegistrationTaken(company.Reach.WholeCompany).Message);

        string? password = null;
        if (!string.IsNullOrEmpty(row.Password) && person.Level == CompanyLevel.Collaborator && person.Id != company.Me
            && company.Reach.Over(person.Level, person.PlacedAt, false) == AccountPower.Account)
        {
            if (!await passwords.AcceptsAsync(row.Password)) return new LineRefused(facts.ShownLogin, ImportLineErrors.PasswordRefused.Message);
            password = row.Password;
        }

        return new LineUpdated(Change(person, facts, sheet), person, password) { SheetKey = facts.SheetKey };
    }

    /// <summary>Puts in the person what the line informs, a blank keeping what is there; whether anything was different.</summary>
    private static bool Change(ImportPerson person, LineFacts facts, ImportSheet sheet)
    {
        var (line, place) = (facts.Line, facts.Place);
        var before = RecordOf(person);
        if (line.Name is { } name && !person.DisplayNameLocked) person.DisplayName = name;
        if (line.Registration is { } registration && person.RegistrationNumber != registration) Renumber(person, registration, facts.Row.Row, sheet);
        person.Email = line.Email ?? person.Email;
        person.Phone = line.Phone ?? person.Phone;
        person.UnitId = place.UnitId ?? person.UnitId;
        person.SectorId = place.SectorId ?? person.SectorId;
        return RecordOf(person) != before;
    }

    private static (string Name, string? Registration, string? Email, string? Phone, Guid? Unit, Guid? Sector) RecordOf(ImportPerson person) =>
        (person.DisplayName, person.RegistrationNumber, person.Email, person.Phone, person.UnitId, person.SectorId);

    private static void Renumber(ImportPerson person, string registration, int row, ImportSheet sheet)
    {
        // the number it leaves is free again for a later line of the sheet
        if (person.RegistrationNumber is { } previous && sheet.Registrations.TryGetValue(previous, out var holder) && holder.Person?.Id == person.Id)
            sheet.Registrations.Remove(previous);
        person.RegistrationNumber = registration;
        sheet.Registrations[registration] = new RegistrationOwner(person, row);
    }
}
