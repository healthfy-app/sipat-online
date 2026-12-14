using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Signup.Links;

namespace SipatOnline.Identity.Application.Platform;

/// <summary>
/// The operator turns the signup of a company's login page off or back on, from the list of companies. It is the same door
/// the company sees in its desk: what it asks stays as it was, who is waiting stays, and the links with a key go on working.
/// </summary>
public sealed class ChangeCompanySignup(PlatformOperatorCheck operation, IPlatformCompanyQueries companies, ISignupLinkStore links, IAuditTrail audit, TimeProvider clock)
    : IUseCase<ChangeCompanySignupCommand, bool>
{
    public async Task<Result<bool>> HandleAsync(ChangeCompanySignupCommand command, CancellationToken cancellationToken)
    {
        if (!operation.Allowed) return Result<bool>.Failure(PlatformDirectoryErrors.CannotChangeSignup);
        if (!await companies.ExistsAsync(command.CompanyId, cancellationToken)) return Result<bool>.Failure(PlatformDirectoryErrors.CompanyNotFound);

        var now = clock.GetUtcNow();
        var door = await links.KeptDoorAsync(command.CompanyId, now, cancellationToken);
        if (door.IsOpen != command.Enabled)
        {
            // written before the save, so that the record and the change go to the database together
            await audit.WriteAsync(new AuditRecord(operation.ActorId ?? "system", new TenantId(command.CompanyId),
                command.Enabled ? "signup.door.opened_by_operation" : "signup.door.closed_by_operation", "signup_link", door.Id.ToString("D"), now), cancellationToken);
            await links.SaveAsync(door with { IsOpen = command.Enabled }, cancellationToken);
        }

        return Result<bool>.Success(command.Enabled);
    }
}
