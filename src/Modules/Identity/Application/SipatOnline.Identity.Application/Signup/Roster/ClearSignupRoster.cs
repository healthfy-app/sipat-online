using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.People;

namespace SipatOnline.Identity.Application.Signup.Roster;

/// <summary>Empties the list. Who already got in by it stays.</summary>
public sealed class ClearSignupRoster(CompanyPeopleAccess people, ISignupRosterStore store, AuditedChange audited, AuditLines lines)
    : IUseCase<ClearSignupRosterCommand, int>
{
    public async Task<Result<int>> HandleAsync(ClearSignupRosterCommand command, CancellationToken cancellationToken)
    {
        var administrator = await people.AdministratorAsync(cancellationToken);
        if (!administrator.IsSuccess) return administrator.Error;
        return await audited.RunAsync(
            async token => Result<int>.Success(await store.ClearAsync(administrator.Value.Tenant, token)),
            removed => lines.SignupRoster(SignupAuditActions.RosterCleared, $"removed={removed}"),
            cancellationToken);
    }
}
