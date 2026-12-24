using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Accounts;
using SipatOnline.Identity.Application.People;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Credentials;

/// <summary>Corrects someone's login, when whoever asks takes care of their account.</summary>
public sealed class ChangeEmployeeLogin(CompanyPeopleAccess people, ICredentialStore credentials, AuditedChange audited, AuditLines lines)
    : IUseCase<ChangeEmployeeLoginCommand, string>
{
    public async Task<Result<string>> HandleAsync(ChangeEmployeeLoginCommand command, CancellationToken cancellationToken)
    {
        var found = await people.FindAsync(command.UserId, AccountPower.Account, cancellationToken);
        if (!found.IsSuccess) return found.Error;
        var login = LoginIdentifier.Create(command.LoginIdentifier);
        if (!login.IsSuccess) return login.Error;
        if (login.Value.Value.Length > LoginIdentifier.MaximumLength) return IdentityErrors.LoginTooLong;

        var person = found.Value;
        if (person.NormalizedLogin == login.Value.NormalizedValue) return Result<string>.Success(person.Login);
        var changed = await audited.RunAsync(
            token => credentials.ChangeLoginAsync(person.Tenant, person.Id, login.Value, token),
            _ => lines.Account(person.Tenant, UserAuditActions.LoginChanged, person.Id),
            cancellationToken);
        return changed.Map(_ => login.Value.Value);
    }
}
