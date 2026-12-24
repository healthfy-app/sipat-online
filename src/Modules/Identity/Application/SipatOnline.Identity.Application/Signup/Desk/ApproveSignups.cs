using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.People;

namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>
/// Lets people in: each becomes a participant with the password they chose. Who cannot (the registration went to
/// someone else meanwhile) stays waiting, with the reason.
/// </summary>
public sealed class ApproveSignups(CompanyPeopleAccess people, SignupApproval approval, AuditedChange audited, AuditLines lines)
    : IUseCase<ApproveSignupsCommand, SignupOutcome>
{
    public async Task<Result<SignupOutcome>> HandleAsync(ApproveSignupsCommand command, CancellationToken cancellationToken)
    {
        var manager = await people.ManagerAsync(cancellationToken);
        if (!manager.IsSuccess) return manager.Error;
        var ids = SignupDeskErrors.Chosen(command.Ids);
        if (!ids.IsSuccess) return ids.Error;
        var approved = await audited.RunAsync(
            token => approval.AdmitAsync(manager.Value, ids.Value, command.WithoutPicture, token),
            result => [.. result.RequestIds.Select(id => lines.SignupRequest(SignupAuditActions.Approved, id))],
            cancellationToken);
        return approved.Map(result => new SignupOutcome(result.RequestIds.Count, result.Left));
    }
}
