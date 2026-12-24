using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.People;

namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>"Não é da minha unidade": who waits is of no unit, and only the administration still sees them.</summary>
public sealed class UnplaceSignups(CompanyPeopleAccess people, ISignupDecisionStore store, AuditedChange audited, AuditLines lines)
    : IUseCase<UnplaceSignupsCommand, SignupOutcome>
{
    public async Task<Result<SignupOutcome>> HandleAsync(UnplaceSignupsCommand command, CancellationToken cancellationToken)
    {
        var manager = await people.ManagerAsync(cancellationToken);
        if (!manager.IsSuccess) return manager.Error;
        var ids = SignupDeskErrors.Chosen(command.Ids);
        if (!ids.IsSuccess) return ids.Error;
        var unplaced = await audited.RunAsync(
            token => UnplaceAsync(manager.Value, ids.Value, token),
            requests => [.. requests.Select(id => lines.SignupRequest(SignupAuditActions.NotOfUnit, id))],
            cancellationToken);
        return unplaced.Map(requests => new SignupOutcome(requests.Length, []));
    }

    private async Task<Result<Guid[]>> UnplaceAsync(CompanyManager manager, Guid[] ids, CancellationToken cancellationToken)
    {
        var (tenant, reach, _) = manager;
        var waiting = await store.HoldAsync(tenant, reach.Narrow(PeopleScope.Everyone), ids, cancellationToken);
        var placed = waiting.Where(request => request.UnitId != null).Select(request => request.Id).ToArray();
        await store.UnplaceAsync(tenant, placed, cancellationToken);
        return Result<Guid[]>.Success(placed);
    }
}
