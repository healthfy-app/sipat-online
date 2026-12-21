using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.People;

namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>
/// Lets people in: each becomes a participant with the password they chose. Who cannot (the registration went to
/// someone else meanwhile) stays waiting, with the reason.
/// </summary>
public sealed class ApproveSignups(CompanyPeopleAccess people, IApplicationUnitOfWork unitOfWork, ISignupDecisionStore store, ISignupSeats seats, SignupApproval approval,
    ISignupAdmissions admissions) : IUseCase<ApproveSignupsCommand, SignupOutcome>
{
    public async Task<Result<SignupOutcome>> HandleAsync(ApproveSignupsCommand command, CancellationToken cancellationToken)
    {
        var manager = await people.ManagerAsync(cancellationToken);
        if (!manager.IsSuccess) return Result<SignupOutcome>.Failure(manager.Error);
        var (tenantId, reach, me) = manager.Value;
        var tenant = tenantId.Value;
        var ids = SignupDeskErrors.Chosen(command.Ids);
        if (!ids.IsSuccess) return Result<SignupOutcome>.Failure(ids.Error);

        List<Guid> entered;
        List<SignupLeftOut> left;
        await using (var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken))
        {
            await store.LockAsync(tenant, ids.Value, cancellationToken);
            var waiting = await store.PendingAsync(tenant, reach.Narrow(PeopleScope.Everyone), ids.Value, cancellationToken);
            if (waiting.Count > 0 && await seats.RefusalAsync(tenant, waiting.Count, reach.WholeCompany, cancellationToken) is { } full)
                return Result<SignupOutcome>.Failure(full);
            (entered, left) = await approval.AdmitAsync(tenant, waiting, me, command.WithoutPicture, cancellationToken);
            // someone saved the same login at the same time (the HR sheet): nothing of this stays
            if (!await store.SaveAsync(cancellationToken)) return Result<SignupOutcome>.Failure(SignupDeskErrors.Conflict);
            // people who arrive while a training is live start with its days already there; in the same transaction, so a
            // delivery that fails leaves them waiting, to be let in again
            if (entered.Count > 0) await admissions.AdmittedAsync(tenant, entered, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        return Result<SignupOutcome>.Success(new SignupOutcome(entered.Count, left));
    }
}
