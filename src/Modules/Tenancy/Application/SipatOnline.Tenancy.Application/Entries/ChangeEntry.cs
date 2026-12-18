using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Application.Entries;

/// <summary>
/// The operation's decision on a company that did not wait for the payment, whenever it wants and as many times as it wants.
/// The payment is not touched: a company let in goes on owing its boleto until the bank, or the operation, says it was paid.
/// </summary>
public sealed class ChangeEntry(EntryDesk desk, ISiteOrderStore orders, EntryDoor door, IApplicationUnitOfWork unitOfWork, EntryLines lines)
    : IUseCase<ChangeEntryCommand, EntryLine>
{
    public async Task<Result<EntryLine>> HandleAsync(ChangeEntryCommand command, CancellationToken cancellationToken)
    {
        if (!desk.IsOperation) return Result<EntryLine>.Failure(EntryErrors.Forbidden);
        if (!Enum.TryParse<EntryStatus>(command.Entry, true, out var to) || !Enum.IsDefined(to) || to == EntryStatus.None)
            return Result<EntryLine>.Failure(EntryErrors.Invalid);
        if (await orders.FindAsync(command.Id, cancellationToken) is not { Entry: not EntryStatus.None } order)
            return Result<EntryLine>.Failure(EntryErrors.NotFound);
        if (order.Entry == to) return Result<EntryLine>.Success(await lines.OfAsync(order, cancellationToken));

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        if (await door.MoveAsync(order.Id, order.Entry, to, desk.Actor, cancellationToken) is not { } moved)
            return Result<EntryLine>.Failure(EntryErrors.Moved);
        await desk.WriteAsync(moved, $"order.entry.{to.ToString().ToLowerInvariant()}", cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result<EntryLine>.Success(await lines.OfAsync(moved, cancellationToken));
    }
}
