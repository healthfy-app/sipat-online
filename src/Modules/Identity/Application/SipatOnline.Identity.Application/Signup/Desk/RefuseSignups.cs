using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.People;
using SipatOnline.Identity.Domain.Signup;

namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>Refuses: what the person sent is deleted at once, and the place goes back to the link.</summary>
public sealed class RefuseSignups(CompanyPeopleAccess people, IApplicationUnitOfWork unitOfWork, ISignupDecisionStore store, SignupDeskHistory history, TimeProvider clock)
    : IUseCase<RefuseSignupsCommand, SignupOutcome>
{
    public async Task<Result<SignupOutcome>> HandleAsync(RefuseSignupsCommand command, CancellationToken cancellationToken)
    {
        var manager = await people.ManagerAsync(cancellationToken);
        if (!manager.IsSuccess) return Result<SignupOutcome>.Failure(manager.Error);
        var (tenantId, reach, me) = manager.Value;
        var ids = SignupDeskErrors.Chosen(command.Ids);
        if (!ids.IsSuccess) return Result<SignupOutcome>.Failure(ids.Error);

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        await store.LockAsync(tenantId.Value, ids.Value, cancellationToken);
        var waiting = await store.PendingAsync(tenantId.Value, reach.Narrow(PeopleScope.Everyone), ids.Value, cancellationToken);
        var now = clock.GetUtcNow();
        foreach (var request in waiting)
        {
            store.Decide(request.Id, SignupStatus.Refused, null, me, now);
            await history.RequestAsync("signup.request.refused", request.Id, cancellationToken);
        }

        foreach (var group in waiting.Where(item => item.LinkId != null).GroupBy(item => item.LinkId!.Value).OrderBy(group => group.Key))
            await store.ReturnPlacesAsync(group.Key, group.Count(), cancellationToken);

        if (!await store.SaveAsync(cancellationToken)) return Result<SignupOutcome>.Failure(SignupDeskErrors.Conflict);
        await transaction.CommitAsync(cancellationToken);
        return Result<SignupOutcome>.Success(new SignupOutcome(waiting.Count, []));
    }
}
