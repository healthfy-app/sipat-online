using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.People;

namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>Someone typed their registration or name wrong: corrected before letting them in. The login follows the registration.</summary>
public sealed class CorrectSignup(
    CompanyPeopleAccess people,
    ISignupDecisionStore decisions,
    ISignupCorrectionStore store,
    SignupRequestEditor editor,
    AuditedChange audited,
    AuditLines lines) : IUseCase<CorrectSignupCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(CorrectSignupCommand command, CancellationToken cancellationToken)
    {
        var manager = await people.ManagerAsync(cancellationToken);
        if (!manager.IsSuccess) return manager.Error;
        return await audited.RunAsync(
            token => CorrectAsync(manager.Value, command, token),
            _ => lines.SignupRequest(SignupAuditActions.Corrected, command.Id),
            cancellationToken);
    }

    private async Task<Result<Done>> CorrectAsync(CompanyManager manager, CorrectSignupCommand command, CancellationToken cancellationToken)
    {
        var (tenant, reach, _) = manager;
        // held until it is saved: who decides about it at the same moment waits, and nothing is written in one already decided
        if (await decisions.HoldAsync(tenant, reach.Narrow(PeopleScope.Everyone), [command.Id], cancellationToken) is not [var request])
            return SignupDeskErrors.Decided;
        var corrected = await editor.ApplyAsync(tenant, reach, request, command, cancellationToken);
        if (!corrected.IsSuccess) return corrected.Error;
        return await store.SaveAsync(tenant, corrected.Value, cancellationToken) ? Done.Success : SignupDeskErrors.RegistrationTaken;
    }
}
