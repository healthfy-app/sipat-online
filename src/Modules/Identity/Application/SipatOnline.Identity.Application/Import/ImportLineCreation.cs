using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Passwords;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Import;

/// <summary>
/// What a line makes of someone new: it needs the name, what the company requires and a password it accepts; without a
/// login, one is made from the name.
/// </summary>
public sealed class ImportLineCreation(IPasswordRules passwords)
{
    public async Task<LineOutcome> CreateAsync(LineFacts facts, ImportCompany company, ImportSheet sheet)
    {
        var (row, line, place) = (facts.Row, facts.Line, facts.Place);
        if (line.Name is not { } name) return Refused(facts, ImportLineErrors.NameMissing);
        if (Missing(line, place, company.Rules) is { } missing) return Refused(facts, missing);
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

        var account = new NewParticipant(Guid.NewGuid(), login.Value, login.NormalizedValue, name, sheet.Now,
            line.Registration, line.Email, line.Phone, place.UnitId, place.SectorId);
        if (string.IsNullOrEmpty(row.Password) || !await passwords.AcceptsAsync(row.Password))
            return new LineRefused(login.Value, ImportLineErrors.PasswordRefused.Message);

        sheet.TakenLogins.Add(login.NormalizedValue);
        if (line.Registration is { } kept) sheet.Registrations[kept] = new RegistrationOwner(null, row.Row);
        return new LineCreated(account, row.Password, new ImportCredential(row.Row, name, login.Value)) { SheetKey = facts.SheetKey };
    }

    /// <summary>The first thing the company requires of a new person that the line does not bring, or null.</summary>
    private static DomainError? Missing(SheetLine line, LinePlace place, RequiredProfileFields rules) =>
        rules.RequireRegistration && line.Registration is null ? ImportLineErrors.RegistrationRequired
        : rules.RequireEmail && line.Email is null ? ImportLineErrors.EmailRequired
        : rules.RequirePhone && line.Phone is null ? ImportLineErrors.PhoneRequired
        : rules.RequireUnit && place.UnitId is null ? ImportLineErrors.UnitRequired
        : rules.RequireSector && place.SectorId is null ? ImportLineErrors.SectorRequired
        : null;

    private static LineRefused Refused(LineFacts facts, DomainError error) => new(facts.ShownLogin, error.Message);
}
