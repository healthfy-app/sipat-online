using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.People;
using SipatOnline.Identity.Application.Signup.Desk;

namespace SipatOnline.Identity.Application.Signup.Roster;

public sealed class RemoveSignupRosterLine(CompanyPeopleAccess people, ISignupRosterStore store, SignupDeskHistory history) : IUseCase<RemoveSignupRosterLineCommand, bool>
{
    public async Task<Result<bool>> HandleAsync(RemoveSignupRosterLineCommand command, CancellationToken cancellationToken)
    {
        var administrator = await people.AdministratorAsync(cancellationToken);
        if (!administrator.IsSuccess) return Result<bool>.Failure(administrator.Error);
        if (!await store.RemoveLineAsync(administrator.Value.Tenant.Value, command.Id, cancellationToken)) return Result<bool>.Failure(SignupRosterErrors.NotFound);
        await history.RosterAsync("signup.roster.line_removed", command.Id.ToString("D"), cancellationToken);
        return await store.SaveAsync(cancellationToken) ? Result<bool>.Success(true) : Result<bool>.Failure(SignupRosterErrors.Failed);
    }
}
