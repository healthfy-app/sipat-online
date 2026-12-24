using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Application.Entries;

/// <summary>
/// The company an order opened by mistake, once the order was joined to the company of its customer: turned off as the
/// operation turns off any company, never deleted, with the record of the one that took its place. The record is written
/// even when it could not be turned off, saying so, and the operation is told.
/// </summary>
public sealed class MadeCompanyOff(ChangeCompanyStatus status, AuditedChange audited, IJoinAlarm alarm, TimeProvider clock)
{
    public Task TurnOffAsync(Guid made, string madeKey, CompanySettings company, SiteOrder joined, string actor, CancellationToken cancellationToken) =>
        audited.RunAsync(
            async token =>
            {
                var off = await status.HandleAsync(new ChangeCompanyStatusCommand(made, IsActive: false), token);
                if (off.IsSuccess) return Result<string>.Success(string.Empty);
                alarm.CompanyStayedOn(joined, made, off.Error);
                return Result<string>.Success($" · não foi desligada ({off.Error.Code})");
            },
            // the line is of the company that was made, and about the one that took its place
            stayed => new AuditRecord(actor, new TenantId(made), CompanyAuditActions.Joined, CompanyAuditActions.Subject, company.Id.ToString("D"),
                clock.GetUtcNow(), $"{madeKey}→{company.Key} · pedido {joined.Number}{stayed}"),
            cancellationToken);
}
