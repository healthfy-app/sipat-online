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
public sealed class MadeCompanyOff(ChangeCompanyStatus status, IAuditTrail audit, IJoinAlarm alarm, TimeProvider clock)
{
    public async Task TurnOffAsync(Guid made, string madeKey, CompanySettings company, SiteOrder joined, string actor, CancellationToken cancellationToken)
    {
        var off = await status.HandleAsync(new ChangeCompanyStatusCommand(made, IsActive: false), cancellationToken);
        if (!off.IsSuccess) alarm.CompanyStayedOn(joined, made, off.Error);
        var detail = $"{madeKey}→{company.Key} · pedido {joined.Number}" + (off.IsSuccess ? string.Empty : $" · não foi desligada ({off.Error.Code})");
        await audit.WriteAsync(new AuditRecord(actor, new TenantId(made), "tenant.joined", "tenant", company.Id.ToString("D"), clock.GetUtcNow(), detail),
            cancellationToken);
    }
}
