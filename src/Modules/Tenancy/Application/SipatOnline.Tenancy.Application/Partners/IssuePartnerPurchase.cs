using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Application.Orders.Buyers;

namespace SipatOnline.Tenancy.Application.Partners;

/// <summary>
/// The panel's "Nova empresa": the address of the site's checkout with a purchase ticket of the partner, so that the company
/// bought there is the partner's and is charged at the partner's table. A partner pays for each company, like anyone: there
/// is no other way to a new one, but its one demonstration.
/// </summary>
public sealed class IssuePartnerPurchase(ActingPartner acting, IPartnerTickets tickets, ISiteMailDesk desk) : IUseCase<IssuePartnerPurchaseCommand, string>
{
    public async Task<Result<string>> HandleAsync(IssuePartnerPurchaseCommand command, CancellationToken cancellationToken) =>
        await acting.ManagedAsync(cancellationToken) is { } partner
            ? Result<string>.Success(desk.PartnerPage(tickets.Issue(partner.Id.Value)))
            : Result<string>.Failure(PartnerErrors.PanelNotFound);
}
