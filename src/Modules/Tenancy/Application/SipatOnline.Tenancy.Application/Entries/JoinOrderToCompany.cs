using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Application.Entries;

/// <summary>
/// "Juntar à empresa {empresa}" in Pendentes: an order of the common checkout whose CNPJ is of a customer becomes another SIPAT
/// of the company the customer has (<see cref="CompanyJoin"/>). Only the operation joins: the site never does it by itself,
/// since anybody with the CNPJ could reopen another's company and change its plan. A renewal, an order whose money went back,
/// and a company that is not there or is off are refused.
/// </summary>
public sealed class JoinOrderToCompany(EntryDesk desk, ISiteOrderStore orders, ICompanySettingsStore companies, CompanyJoin join,
    IApplicationUnitOfWork unitOfWork, EntryLines lines)
    : IUseCase<JoinOrderToCompanyCommand, EntryLine>
{
    public async Task<Result<EntryLine>> HandleAsync(JoinOrderToCompanyCommand command, CancellationToken cancellationToken)
    {
        if (!desk.IsOperation) return Result<EntryLine>.Failure(EntryErrors.Forbidden);
        if (await orders.FindAsync(command.OrderId, cancellationToken) is not { } order) return Result<EntryLine>.Failure(EntryErrors.NotFound);
        if (await companies.FindAsync(command.CompanyId, cancellationToken) is not { IsDemo: false } company)
            return Result<EntryLine>.Failure(EntryErrors.JoinCompanyNotFound);
        if (Refusal(order, company) is { } refusal) return Result<EntryLine>.Failure(refusal);

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        if (await join.JoinAsync(order, company, desk.Actor, cancellationToken) is not { } joined)
            return Result<EntryLine>.Failure(EntryErrors.Moved);
        await desk.WriteAsync(joined, "order.joined", cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result<EntryLine>.Success(await lines.OfAsync(joined, cancellationToken));
    }

    private static DomainError? Refusal(SiteOrder order, CompanySettings company) => order switch
    {
        { IsRenewal: true } => EntryErrors.JoinRenewal,
        { Payment: OrderPaymentStatus.Refunded } => EntryErrors.JoinRefunded,
        _ when order.CompanyId == company.Id => EntryErrors.JoinSameCompany,
        _ when !company.IsActive => EntryErrors.JoinCompanyInactive,
        _ => null,
    };
}
