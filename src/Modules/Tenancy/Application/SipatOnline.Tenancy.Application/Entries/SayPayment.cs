using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Application.Entries;

/// <summary>
/// The operation says by hand where the money of an order is, as when the company paid by a bank transfer or sent the
/// receipt before the bank told the gateway. Said to be paid, the order is worth as much as one the gateway confirmed, and
/// keeps the mark of who said it until the gateway says the same. Back to waiting or given back, the company's door stays as
/// it is: that is another decision. A renewal given back is undone too: its company goes back to the date, plan and limit it had.
/// </summary>
public sealed class SayPayment(EntryDesk desk, ISiteOrderStore orders, ISiteEntryStore entries, PaidOrder paid, IApplicationUnitOfWork unitOfWork,
    EntryLines lines)
    : IUseCase<SayPaymentCommand, EntryLine>
{
    public async Task<Result<EntryLine>> HandleAsync(SayPaymentCommand command, CancellationToken cancellationToken)
    {
        if (!desk.IsOperation) return Result<EntryLine>.Failure(EntryErrors.Forbidden);
        if (!Enum.TryParse<OrderPaymentStatus>(command.Payment, true, out var to) || !Enum.IsDefined(to))
            return Result<EntryLine>.Failure(EntryErrors.Invalid);
        if (await orders.FindAsync(command.Id, cancellationToken) is not { Entry: not EntryStatus.None } order)
            return Result<EntryLine>.Failure(EntryErrors.NotFound);
        if (order.Payment == to) return Result<EntryLine>.Success(await lines.OfAsync(order, cancellationToken));
        if (Refusal(order, to) is { } refusal) return Result<EntryLine>.Failure(refusal);

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        if (!await entries.SayPaymentAsync(order.Id, order.Status, to, desk.Now, cancellationToken))
            return Result<EntryLine>.Failure(EntryErrors.Moved);
        if (to == OrderPaymentStatus.Paid) await paid.FollowAsync(order.Id, desk.Actor, cancellationToken);
        if (to == OrderPaymentStatus.Refunded) await paid.GivenBackAsync(order, desk.Actor, cancellationToken);
        await desk.WriteAsync(order, $"order.payment.{to.ToString().ToLowerInvariant()}", cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result<EntryLine>.Success(await lines.OfAsync(await orders.FindAsync(order.Id, cancellationToken) ?? order, cancellationToken));
    }

    private static DomainError? Refusal(SiteOrder order, OrderPaymentStatus to) => to switch
    {
        OrderPaymentStatus.Refunded when order.Payment != OrderPaymentStatus.Paid => EntryErrors.NeverPaid,
        OrderPaymentStatus.Pending when order is { PaidAt: not null, PaidByHand: false } => EntryErrors.Confirmed,
        _ => null,
    };
}
