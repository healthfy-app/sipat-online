using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.People;

namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>"Não é da minha unidade": who waits is of no unit, and only the administration still sees them.</summary>
public sealed class UnplaceSignups(SignupDecisions decisions, ISignupDecisionStore store) : IUseCase<UnplaceSignupsCommand, SignupOutcome>
{
    public Task<Result<SignupOutcome>> HandleAsync(UnplaceSignupsCommand command, CancellationToken cancellationToken) =>
        decisions.TakeAsync(command.Ids, SignupAuditActions.NotOfUnit, UnplaceAsync, cancellationToken);

    private async Task<Result<SignupDecided>> UnplaceAsync(CompanyManager manager, Guid[] ids, CancellationToken cancellationToken)
    {
        var (tenant, reach, _) = manager;
        var waiting = await store.HoldAsync(tenant, reach.Narrow(PeopleScope.Everyone), ids, cancellationToken);
        var placed = waiting.Where(request => request.UnitId != null).Select(request => request.Id).ToArray();
        await store.UnplaceAsync(tenant, placed, cancellationToken);
        return Result<SignupDecided>.Success(new SignupDecided(placed, []));
    }
}
