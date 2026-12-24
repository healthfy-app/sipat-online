using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Tenancy.Application.Entries;

/// <summary>
/// The operation's decision on a company that did not wait for the payment, whenever it wants and as many times as it wants.
/// The payment is not touched: a company let in goes on owing its boleto until the bank, or the operation, says it was paid.
/// </summary>
public sealed class ChangeEntry(EntryDesk desk, ISiteOrderStore orders, EntryDoor door, EntryLines lines)
    : IUseCase<ChangeEntryCommand, EntryLine>
{
    public async Task<Result<EntryLine>> HandleAsync(ChangeEntryCommand command, CancellationToken cancellationToken)
    {
        if (!desk.IsOperation) return Result<EntryLine>.Failure(EntryErrors.Forbidden);
        if (Choice.Of<EntryStatus>(command.Entry) is not { } to || to == EntryStatus.None)
            return Result<EntryLine>.Failure(EntryErrors.Invalid);
        if (await orders.FindAsync(command.Id, cancellationToken) is not { Entry: not EntryStatus.None } order)
            return Result<EntryLine>.Failure(EntryErrors.NotFound);
        if (order.Entry == to) return Result<EntryLine>.Success(await lines.OfAsync(order, cancellationToken));

        var moved = await desk.KeepAsync(
            async token => await door.MoveAsync(order.Id, order.Entry, to, desk.Actor, token) is { } now ? Result<SiteOrder>.Success(now) : EntryErrors.Moved,
            EntryAuditActions.Of(to), cancellationToken);
        return moved.IsSuccess ? Result<EntryLine>.Success(await lines.OfAsync(moved.Value, cancellationToken)) : moved.Error;
    }
}
