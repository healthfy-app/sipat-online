using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Entries;

namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>
/// The operator turns a company off or back on. An inactive company keeps everything it has, but its address stops answering:
/// nobody signs in, nobody watches, and the next run of the certificate script takes its host off the HTTPS certificate.
/// Turning it back on brings all of it back. A company of the site that asked to come in before it paid has an entry as well,
/// which follows in the same transaction.
/// </summary>
public sealed class ChangeCompanyStatus(CompanyDesk desk, OperationDesk operation, EntryDoor door)
    : IUseCase<ChangeCompanyStatusCommand, Done>
{
    // the store makes the address cache forget the company, so the change holds from the next request
    public async Task<Result<Done>> HandleAsync(ChangeCompanyStatusCommand command, CancellationToken cancellationToken) =>
        (await desk.ChangeAsync(command.CompanyId, new CompanyChange(TenancyErrors.StatusForbidden, TenancyErrors.StatusNotFound,
            company => company with { IsActive = command.IsActive },
            command.IsActive ? CompanyAuditActions.Reactivated : CompanyAuditActions.Deactivated)
        {
            // even for a company already as asked: its entry may still say something else
            Then = token => door.FollowAsync(command.CompanyId, command.IsActive, operation.Actor, token),
        }, cancellationToken)).AsDone();
}
