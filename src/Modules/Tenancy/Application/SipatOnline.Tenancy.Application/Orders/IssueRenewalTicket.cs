using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Mail;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// The panel's "Fazer outra SIPAT": the address of the site's checkout with a renewal ticket of the company of the request,
/// so that the purchase reopens this company and no other. Who may ask is the route's to say; there is no company to renew on
/// the operation's own address.
/// </summary>
public sealed class IssueRenewalTicket(ITenantContext tenantContext, IRenewalTickets tickets, ISiteMailDesk desk)
    : IUseCase<IssueRenewalTicketCommand, string>
{
    public Task<Result<string>> HandleAsync(IssueRenewalTicketCommand command, CancellationToken cancellationToken) =>
        Task.FromResult(tenantContext.CurrentTenantId is { } company
            ? Result<string>.Success(desk.RenewPage(tickets.Issue(company.Value)))
            : Result<string>.Failure(SiteOrderErrors.RenewalNoCompany));
}
