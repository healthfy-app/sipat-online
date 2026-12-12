using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.People;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Credentials;

/// <summary>Corrects someone's login, when whoever asks takes care of their account.</summary>
public sealed class ChangeEmployeeLogin(CompanyPeopleAccess people, ICredentialStore credentials, UserJournal journal)
    : IUseCase<ChangeEmployeeLoginCommand, string>
{
    public async Task<Result<string>> HandleAsync(ChangeEmployeeLoginCommand command, CancellationToken cancellationToken)
    {
        var found = await people.FindAsync(command.UserId, AccountPower.Account, cancellationToken);
        if (!found.IsSuccess) return Result<string>.Failure(found.Error);
        var login = LoginIdentifier.Create(command.LoginIdentifier);
        if (!login.IsSuccess) return Result<string>.Failure(login.Error);
        if (login.Value.Value.Length > LoginIdentifier.MaximumLength) return Result<string>.Failure(IdentityErrors.LoginTooLong);
        var person = found.Value;
        if (person.NormalizedLogin == login.Value.NormalizedValue) return Result<string>.Success(person.Login);

        // the audit goes in the same save as the change: written after it, it would never be saved
        await journal.WriteAsync(UserAuditActions.LoginChanged, command.UserId, cancellationToken);
        var changed = await credentials.ChangeLoginAsync(person.Tenant, command.UserId, login.Value, cancellationToken);
        return changed.IsSuccess ? Result<string>.Success(login.Value.Value) : Result<string>.Failure(changed.Error);
    }
}
