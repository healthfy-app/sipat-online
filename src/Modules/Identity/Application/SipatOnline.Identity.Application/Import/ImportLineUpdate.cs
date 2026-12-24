using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Passwords;
using SipatOnline.Identity.Domain.Import;

namespace SipatOnline.Identity.Application.Import;

/// <summary>
/// What a line does to someone who exists: only what it informs changes; the login and the active flag stay as they are.
/// The password of the sheet is a collaborator's new password; an administrator's, a coordinator's and one's own are
/// changed one by one only. The e-mail a new password is sent to stays too, when it is of an administrator whose account is
/// not of whoever imports.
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

        return new LineUpdated(Change(person, facts, company, sheet), person, password) { SheetKey = facts.SheetKey };
    }

    /// <summary>Puts in the person what the line informs; whether anything was different.</summary>
    private static bool Change(ImportPerson person, LineFacts facts, ImportCompany company, ImportSheet sheet)
    {
        if (facts.Line.Registration is { } registration && person.RegistrationNumber != registration) sheet.Renumber(person, registration, facts.Row.Row);
        return person.Take(facts.Line, facts.Place, company);
    }
}
