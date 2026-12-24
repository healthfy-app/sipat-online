using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>
/// Lets people in: each becomes a participant with the password they chose. Who cannot (the registration went to
/// someone else meanwhile) stays waiting, with the reason.
/// </summary>
public sealed class ApproveSignups(SignupDecisions decisions, SignupApproval approval) : IUseCase<ApproveSignupsCommand, SignupOutcome>
{
    public Task<Result<SignupOutcome>> HandleAsync(ApproveSignupsCommand command, CancellationToken cancellationToken) =>
        decisions.TakeAsync(command.Ids, SignupAuditActions.Approved,
            (manager, ids, token) => approval.AdmitAsync(manager, ids, command.WithoutPicture, token), cancellationToken);
}
