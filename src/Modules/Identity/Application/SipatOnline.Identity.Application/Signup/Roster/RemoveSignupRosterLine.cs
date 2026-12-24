using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.People;
using SipatOnline.Identity.Domain.Signup.Roster;

namespace SipatOnline.Identity.Application.Signup.Roster;

/// <summary>Takes one line out of the HR list.</summary>
public sealed class RemoveSignupRosterLine(CompanyPeopleAccess people, ISignupRosterStore store, AuditedChange audited, AuditLines lines)
    : IUseCase<RemoveSignupRosterLineCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(RemoveSignupRosterLineCommand command, CancellationToken cancellationToken)
    {
        var administrator = await people.AdministratorAsync(cancellationToken);
        if (!administrator.IsSuccess) return administrator.Error;
        return await audited.RunAsync(
            async token => await store.RemoveLineAsync(administrator.Value.Tenant, command.Id, token) ? Done.Success : SignupRosterErrors.NotFound,
            _ => lines.SignupRoster(SignupAuditActions.RosterLineRemoved, command.Id.ToString("D")),
            cancellationToken);
    }
}
