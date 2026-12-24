using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Passwords;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Import;

/// <summary>
/// What a line makes of someone new: it needs the name and a password the platform accepts; without a login, one is made
/// from the name.
/// </summary>
public sealed class ImportLineCreation(IPasswordRules passwords)
{
    public async Task<LineOutcome> CreateAsync(LineFacts facts, ImportCompany company, ImportSheet sheet)
    {
        var (row, line, place) = (facts.Row, facts.Line, facts.Place);
        if (line.Name is not { } name) return Refused(facts, ImportLineErrors.NameMissing);
        if (line.Registration is { } registration && sheet.Registrations.ContainsKey(registration))
            return Refused(facts, ImportLineErrors.RegistrationTaken(company.Reach.WholeCompany));
        // without a login, a name already in the company is most likely that person under an older login or registration
        if (SheetText.IsBlank(row.Login) && company.ParticipantNameKeys.Contains(ProfileText.CatalogKey(name)))
            return new LineRefused(null, ImportLineErrors.NameInCompany.Message);

        var login = facts.Login;
        if (login is null)
        {
            var generated = LoginIdentifier.Create(GeneratedLogin.For(name, sheet.TakenLogins));
            if (!generated.IsSuccess) return new LineRefused(null, generated.Error.Message);
            login = generated.Value;
        }

        var account = User.Create(company.Tenant, login.Value, name, sheet.Now);
        if (!account.IsSuccess) return new LineRefused(login.Value, account.Error.Message);
        if (string.IsNullOrEmpty(row.Password) || !await passwords.AcceptsAsync(row.Password))
            return new LineRefused(login.Value, ImportLineErrors.PasswordRefused.Message);

        sheet.TakenLogins.Add(login.NormalizedValue);
        if (line.Registration is { } kept) sheet.Registrations[kept] = new RegistrationOwner(null, row.Row);
        var person = new NewParticipant(account.Value, line.Registration, line.Email, line.Phone, place.UnitId, place.SectorId);
        return new LineCreated(person, row.Password, new ImportCredential(row.Row, name, login.Value)) { SheetKey = facts.SheetKey };
    }

    private static LineRefused Refused(LineFacts facts, DomainError error) => new(facts.ShownLogin, error.Message);
}
