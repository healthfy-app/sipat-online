using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Mail;

namespace SipatOnline.Tenancy.Application.Orders.Renewals;

/// <summary>
/// The panel's "Fazer outra SIPAT": the address of the site's checkout with a renewal ticket of the company of the request,
/// so that the purchase reopens this company and no other. The ticket carries the name and e-mail of who asked, for a company
/// that never bought on the site. Who may ask is the route's to say; there is no company to renew on the operation's own address.
/// </summary>
public sealed class IssueRenewalTicket(ITenantContext tenantContext, ICurrentActor actor, IRenewalContacts contacts, IRenewalTickets tickets,
    ISiteMailDesk desk)
    : IUseCase<IssueRenewalTicketCommand, string>
{
    public async Task<Result<string>> HandleAsync(IssueRenewalTicketCommand command, CancellationToken cancellationToken)
    {
        if (tenantContext.CurrentTenantId is not { } company) return Result<string>.Failure(SiteOrderErrors.RenewalNoCompany);

        var asker = await contacts.FindAsync(actor.UserId, cancellationToken);
        return Result<string>.Success(desk.RenewPage(tickets.Issue(new RenewalTicketData(company.Value, asker?.Name, asker?.Email))));
    }
}
