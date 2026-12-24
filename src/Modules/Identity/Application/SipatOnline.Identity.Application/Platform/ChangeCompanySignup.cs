using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Signup;
using SipatOnline.Identity.Application.Signup.Links;

namespace SipatOnline.Identity.Application.Platform;

/// <summary>
/// The operator turns the signup of a company's login page off or back on, from the list of companies. It is the same door
/// the company sees in its desk: what it asks stays as it was, who is waiting stays, and the links with a key go on working.
/// </summary>
public sealed class ChangeCompanySignup(
    PlatformOperatorCheck operation,
    IPlatformCompanyQueries companies,
    ISignupLinkStore links,
    AuditedChange audited,
    AuditLines lines,
    TimeProvider clock) : IUseCase<ChangeCompanySignupCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(ChangeCompanySignupCommand command, CancellationToken cancellationToken)
    {
        if (!operation.Allowed) return PlatformDirectoryErrors.CannotChangeSignup;
        if (!await companies.ExistsAsync(command.CompanyId, cancellationToken)) return PlatformDirectoryErrors.CompanyNotFound;

        var company = new TenantId(command.CompanyId);
        var door = await links.KeptDoorAsync(company, clock.GetUtcNow(), cancellationToken);
        if (door.IsOpen == command.Enabled) return Done.Success;
        return await audited.RunAsync(
            token => links.UpdateAsync(door with { IsOpen = command.Enabled }, token),
            _ => lines.SignupLink(company, command.Enabled ? SignupAuditActions.DoorOpenedByOperation : SignupAuditActions.DoorClosedByOperation, door.Id),
            cancellationToken);
    }
}
