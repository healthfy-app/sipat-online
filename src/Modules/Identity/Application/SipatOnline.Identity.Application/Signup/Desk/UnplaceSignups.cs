using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.People;

namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>"Não é da minha unidade": who waits is of no unit, and only the administration still sees them.</summary>
public sealed class UnplaceSignups(CompanyPeopleAccess people, IApplicationUnitOfWork unitOfWork, ISignupDecisionStore store, SignupDeskHistory history)
    : IUseCase<UnplaceSignupsCommand, SignupOutcome>
{
    public async Task<Result<SignupOutcome>> HandleAsync(UnplaceSignupsCommand command, CancellationToken cancellationToken)
    {
        var manager = await people.ManagerAsync(cancellationToken);
        if (!manager.IsSuccess) return Result<SignupOutcome>.Failure(manager.Error);
        var (tenantId, reach, _) = manager.Value;
        var ids = SignupDeskErrors.Chosen(command.Ids);
        if (!ids.IsSuccess) return Result<SignupOutcome>.Failure(ids.Error);

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        await store.LockAsync(tenantId.Value, ids.Value, cancellationToken);
        var waiting = (await store.PendingAsync(tenantId.Value, reach.Narrow(PeopleScope.Everyone), ids.Value, cancellationToken)).Where(item => item.UnitId != null).ToArray();
        foreach (var request in waiting)
        {
            store.Unplace(request.Id);
            await history.RequestAsync("signup.request.not_of_unit", request.Id, cancellationToken);
        }

        if (!await store.SaveAsync(cancellationToken)) return Result<SignupOutcome>.Failure(SignupDeskErrors.Conflict);
        await transaction.CommitAsync(cancellationToken);
        return Result<SignupOutcome>.Success(new SignupOutcome(waiting.Length, []));
    }
}
