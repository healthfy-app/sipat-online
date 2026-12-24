using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// An order becomes a company: a paid one at once, and one that waits for its boleto with the door closed, until the
/// operation lets it in or the payment comes. The order is taken first, inside the transaction: of two clicks only one
/// creates, a refusal (an address taken, a short password) gives the order back as it was, and whoever pays it or lets it in
/// meanwhile waits for the company to be there. The e-mail is asked in the same transaction: the welcome, to leave once the
/// new address has its certificate, or the request to the operation.
/// </summary>
public sealed class ActivateSiteOrder(ISiteOrderStore orders, ISiteOrderTickets tickets, IApplicationUnitOfWork unitOfWork, SiteCompanyOpener opener,
    ISiteMailOutbox mails, ISiteMailDesk desk)
    : IUseCase<ActivateSiteOrderCommand, SiteOrderView>
{
    public async Task<Result<SiteOrderView>> HandleAsync(ActivateSiteOrderCommand command, CancellationToken cancellationToken)
    {
        if (tickets.Read(command.Ticket) is not { } id || await orders.FindAsync(id, cancellationToken) is not { } order)
            return Result<SiteOrderView>.Failure(SiteOrderErrors.NotFound);
        // a renewal's company is there already, and its buyer comes in with the password they have
        if (order.IsRenewal) return Result<SiteOrderView>.Failure(SiteOrderErrors.AlreadyUsed);
        if (order is { Status: SiteOrderStatus.Pending, Entry: EntryStatus.None }) return Result<SiteOrderView>.Failure(SiteOrderErrors.NotPaid);

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        // read again once it is taken: it may have been paid or let in since, and from here on nobody changes it
        if (!await orders.MarkActiveAsync(id, cancellationToken) || await orders.FindAsync(id, cancellationToken) is not { } taken)
            return Result<SiteOrderView>.Failure(SiteOrderErrors.AlreadyUsed);
        if (taken.Entry == EntryStatus.Blocked) return Result<SiteOrderView>.Failure(SiteOrderErrors.EntryBlocked);

        var key = string.IsNullOrWhiteSpace(command.Key) ? taken.Buyer.Key : command.Key;
        var opened = await opener.OpenAsync(taken with { Buyer = taken.Buyer with { Key = key } }, command.Password, cancellationToken);
        if (!opened.IsSuccess) return Result<SiteOrderView>.Failure(opened.Error);

        await orders.SetCompanyAsync(id, opened.Value.Id.Value, opened.Value.Key.Value, opened.Value.CreatedAt, cancellationToken);
        if (taken.IsLetIn) await mails.AddAsync(SiteMailKind.PortalOpened, id, desk.WelcomeAfter, cancellationToken);
        else await mails.AddAsync(SiteMailKind.EntryRequested, id, TimeSpan.Zero, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result<SiteOrderView>.Success(new SiteOrderView(command.Ticket!, taken with
        {
            CompanyId = opened.Value.Id.Value,
            Buyer = taken.Buyer with { Key = opened.Value.Key.Value },
        }));
    }
}
