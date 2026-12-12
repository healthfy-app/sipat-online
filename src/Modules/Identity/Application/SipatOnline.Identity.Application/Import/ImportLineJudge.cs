using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Import;

/// <summary>
/// What one line of the sheet comes to: it is read, the person it names is found, and whoever is out of reach, above,
/// repeated or put in a unit that is not theirs is refused; the rest is an update of someone who exists or someone new.
/// </summary>
public sealed class ImportLineJudge(ImportLineUpdate update, ImportLineCreation creation)
{
    public async Task<LineOutcome> JudgeAsync(ImportRow row, ImportCompany company, ImportSheet sheet)
    {
        var read = SheetLine.Read(row);
        if (!read.IsSuccess) return new LineRefused(SheetText.Trimmed(row.Login), read.Error.Message);
        var line = read.Value;

        LoginIdentifier? login = null;
        if (SheetText.Lookup(row.Login, line.Registration) is { } lookup)
        {
            var named = LoginIdentifier.Create(lookup);
            if (!named.IsSuccess) return new LineRefused(lookup.Trim(), named.Error.Message);
            if (named.Value.Value.Length > LoginIdentifier.MaximumLength) return new LineRefused(lookup.Trim(), ImportLineErrors.LoginTooLong.Message);
            login = named.Value;
        }

        if (Find(row, line, login, company, sheet, out var person) is { } unknown) return new LineRefused(login?.Value, unknown.Message);

        // who is out of reach is not even said to exist; who is above is not changed by a sheet of who is below
        if (person is not null && company.Reach.Over(person.Level, person.PlacedAt, person.Id == company.Me) is var power and < AccountPower.Record)
            return new LineRefused(login?.Value, (power == AccountPower.None ? ImportLineErrors.InUse : ImportLineErrors.AdministratorKeeps).Message);

        // the form of one person creates; it never overwrites someone who already exists
        if (sheet.CreateOnly && person is not null) return new LineRefused(login?.Value, ImportLineErrors.AlreadyExists.Message);

        var sheetKey = person is not null ? "login:" + person.NormalizedLogin
            : login is not null ? "login:" + login.NormalizedValue
            : line.Name is not null ? "name:" + ProfileText.CatalogKey(line.Name) : null;
        if (sheetKey is not null && sheet.FirstRowOf.TryGetValue(sheetKey, out var firstRow))
            return new LineRefused(login?.Value, (person is not null ? ImportLineErrors.PersonRepeated(firstRow)
                : login is not null ? ImportLineErrors.LoginRepeated(firstRow)
                : ImportLineErrors.NameRepeated(firstRow)).Message);

        var place = LinePlace.Resolve(row, person, company);
        if (!place.IsSuccess) return new LineRefused(login?.Value, place.Error.Message);

        var facts = new LineFacts(row, line, login, place.Value, sheetKey);
        return person is not null
            ? await update.ApplyAsync(facts, person, company, sheet)
            : await creation.CreateAsync(facts, company, sheet);
    }

    /// <summary>
    /// Who the line names: whoever has the login, or, when only the registration came, whoever has it stored or as the
    /// login, and they must be the same. Null when nobody does; the refusal when the registration is not theirs to name.
    /// </summary>
    private static DomainError? Find(ImportRow row, SheetLine line, LoginIdentifier? login, ImportCompany company, ImportSheet sheet, out ImportPerson? person)
    {
        company.People.TryGetValue(login?.NormalizedValue ?? string.Empty, out var byLogin);
        // older logins are the registration as it was typed ("12.345-6"), before registrations were standardized
        if (byLogin is null && SheetText.IsBlank(row.Login) && !SheetText.IsBlank(row.RegistrationNumber)
            && LoginIdentifier.Create(row.RegistrationNumber) is { IsSuccess: true } typed)
            company.People.TryGetValue(typed.Value.NormalizedValue, out byLogin);

        person = byLogin;
        if (!SheetText.IsBlank(row.Login) || line.Registration is not { } registration || !sheet.Registrations.TryGetValue(registration, out var owner))
            return null;

        person = null;
        if (owner.Person is null && owner.Row is { } ownerRow) return ImportLineErrors.RegistrationRepeated(ownerRow);
        if (owner.Person is null || (byLogin is not null && byLogin.Id != owner.Person.Id)) return ImportLineErrors.RegistrationTaken(company.Reach.WholeCompany);
        person = owner.Person;
        return null;
    }
}
