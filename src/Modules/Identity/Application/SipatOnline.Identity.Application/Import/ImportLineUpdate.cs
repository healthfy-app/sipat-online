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

    /// <summary>Puts in the person what the line informs; whether anything was different.</summary>
    private static bool Change(ImportPerson person, LineFacts facts, ImportSheet sheet)
    {
        var (line, place) = (facts.Line, facts.Place);
        var changed = false;
        if (line.Name is { } name && !person.DisplayNameLocked && person.DisplayName != name)
        {
            person.DisplayName = name;
            changed = true;
        }

        if (line.Registration is { } registration && person.RegistrationNumber != registration)
        {
            // the number it leaves is free again for a later line of the sheet
            if (person.RegistrationNumber is { } previous && sheet.Registrations.TryGetValue(previous, out var previousHolder) && previousHolder.Person?.Id == person.Id)
                sheet.Registrations.Remove(previous);
            person.RegistrationNumber = registration;
            sheet.Registrations[registration] = new RegistrationOwner(person, facts.Row.Row);
            changed = true;
        }

        if (line.Email is { } email && person.Email != email)
        {
            person.Email = email;
            changed = true;
        }

        if (line.Phone is { } phone && person.Phone != phone)
        {
            person.Phone = phone;
            changed = true;
        }

        if (place.UnitId is { } unit && person.UnitId != unit)
        {
            person.UnitId = unit;
            changed = true;
        }

        if (place.SectorId is { } sector && person.SectorId != sector)
        {
            person.SectorId = sector;
            changed = true;
        }

        return changed;
    }
}
