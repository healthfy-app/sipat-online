using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.People;

namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>Refuses: what the person sent is deleted at once, and the place goes back to the link.</summary>
public sealed class RefuseSignups(CompanyPeopleAccess people, ISignupDecisionStore store, AuditedChange audited, AuditLines lines, TimeProvider clock)
    : IUseCase<RefuseSignupsCommand, SignupOutcome>
{
    public async Task<Result<SignupOutcome>> HandleAsync(RefuseSignupsCommand command, CancellationToken cancellationToken)
    {
        var manager = await people.ManagerAsync(cancellationToken);
        if (!manager.IsSuccess) return manager.Error;
        var ids = SignupDeskErrors.Chosen(command.Ids);
        if (!ids.IsSuccess) return ids.Error;
        var refused = await audited.RunAsync(
            token => RefuseAsync(manager.Value, ids.Value, token),
            requests => [.. requests.Select(id => lines.SignupRequest(SignupAuditActions.Refused, id))],
            cancellationToken);
        return refused.Map(requests => new SignupOutcome(requests.Length, []));
    }

    private async Task<Result<Guid[]>> RefuseAsync(CompanyManager manager, Guid[] ids, CancellationToken cancellationToken)
    {
        var (tenant, reach, me) = manager;
        var waiting = await store.HoldAsync(tenant, reach.Narrow(PeopleScope.Everyone), ids, cancellationToken);
        var refused = waiting.Select(request => request.Id).ToArray();
        await store.RefuseAsync(tenant, refused, me, clock.GetUtcNow(), cancellationToken);
        // always in the same order, so two people refusing at the same moment do not wait for each other
        foreach (var link in waiting.Where(request => request.LinkId != null).GroupBy(request => request.LinkId!.Value).OrderBy(link => link.Key))
            await store.ReturnPlacesAsync(link.Key, link.Count(), cancellationToken);
        return Result<Guid[]>.Success(refused);
    }
}
